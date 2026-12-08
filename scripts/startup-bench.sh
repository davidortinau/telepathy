#!/usr/bin/env bash
# Cold-start benchmark for Telepathic on the iOS simulator, an iOS device, or an Android device/emulator.
# The app must be built with -p:StartupTrace=true. See docs/startup-benchmark.md.
#
# usage: scripts/startup-bench.sh --platform ios-sim|ios-device|android --app <path to .app or .apk>
#                                 [--id <bundle id or package>] [--device <udid or adb serial>]
#                                 [--runs 10] [--label name] [--out bench-results] [--no-install]
#
# The script only installs and launches the app. It never uninstalls it or clears app data.
set -euo pipefail

PLATFORM=""; APP=""; ID="com.simplyprofound.telepathic"; DEVICE=""; RUNS=10; LABEL=""; OUT="bench-results"; INSTALL=1
while [ $# -gt 0 ]; do
	case "$1" in
		--platform) PLATFORM=$2; shift 2 ;;
		--app) APP=$2; shift 2 ;;
		--id) ID=$2; shift 2 ;;
		--device) DEVICE=$2; shift 2 ;;
		--runs) RUNS=$2; shift 2 ;;
		--label) LABEL=$2; shift 2 ;;
		--out) OUT=$2; shift 2 ;;
		--no-install) INSTALL=0; shift ;;
		-h|--help) sed -n 2,9p "$0"; exit 0 ;;
		*) echo "Unknown option: $1" >&2; exit 1 ;;
	esac
done
[ -z "$PLATFORM" ] && { echo "--platform is required" >&2; exit 1; }
[ $INSTALL -eq 1 ] && [ -z "$APP" ] && { echo "--app is required (or use --no-install)" >&2; exit 1; }
LABEL=${LABEL:-$PLATFORM}
TIMEOUT_S=60
mkdir -p "$OUT/logs"
CSV="$OUT/$LABEL.csv"

case "$PLATFORM" in
	ios-sim)
		if [ -z "$DEVICE" ]; then
			DEVICE=$(xcrun simctl list devices booted -j | python3 -c 'import json,sys;d=[x["udid"] for v in json.load(sys.stdin)["devices"].values() for x in v];print(d[0] if d else "")')
			[ -z "$DEVICE" ] && { echo "No booted simulator. Boot one or pass --device." >&2; exit 1; }
		fi
		BOOTED=$(xcrun simctl list devices booted | grep -c "(Booted)" || true)
		[ "$BOOTED" -gt 1 ] && echo "WARNING: $BOOTED simulators are booted. Shut down the others for stable numbers."
		RUNTIME=$(xcrun simctl list devices -j | python3 -c "import json,sys;print([k for k,v in json.load(sys.stdin)['devices'].items() if any(x['udid']=='$DEVICE' for x in v)][0].split('.')[-1])")
		ENV_INFO="$(xcrun simctl list devices | grep "$DEVICE" | sed -E 's/^ *//; s/ \(Booted\)//') $RUNTIME"
		;;
	ios-device)
		[ -z "$DEVICE" ] && { echo "--device is required for ios-device (see: xcrun devicectl list devices)" >&2; exit 1; }
		ENV_INFO=$(xcrun devicectl list devices 2>/dev/null | grep "$DEVICE" | sed 's/  */ /g' || echo "$DEVICE")
		;;
	android)
		ADB="adb"; [ -n "$DEVICE" ] && ADB="adb -s $DEVICE"
		ENV_INFO="$($ADB shell getprop ro.product.model | tr -d '\r') Android $($ADB shell getprop ro.build.version.release | tr -d '\r') $($ADB shell getprop ro.product.cpu.abi | tr -d '\r')"
		;;
	*) echo "Unknown platform: $PLATFORM" >&2; exit 1 ;;
esac
echo "Target: $ENV_INFO"

# On an iOS device, the launch uses --terminate-existing, so each run starts a new process.
stop_app() {
	case "$PLATFORM" in
		ios-sim) xcrun simctl terminate "$DEVICE" "$ID" >/dev/null 2>&1 || true ;;
		android) $ADB shell am force-stop "$ID" ;;
	esac
}

if [ $INSTALL -eq 1 ]; then
	echo "Installing $APP"
	case "$PLATFORM" in
		ios-sim) stop_app; xcrun simctl install "$DEVICE" "$APP" ;;
		ios-device) xcrun devicectl device install app --device "$DEVICE" "$APP" >/dev/null ;;
		android) $ADB install -r "$APP" >/dev/null ;;
	esac
fi
if [ "$PLATFORM" = "android" ]; then
	ACTIVITY=$($ADB shell cmd package resolve-activity --brief "$ID" | tail -1 | tr -d '\r')
fi

# Launch once and write the app's [trace]/[bench] lines to $1. Prints the Android TotalTime (or nothing).
launch() {
	local log=$1 total="" bg="" deadline=$((SECONDS + TIMEOUT_S))
	: > "$log"
	case "$PLATFORM" in
		ios-sim)
			xcrun simctl launch --console-pty "$DEVICE" "$ID" > "$log" 2>&1 &
			bg=$! ;;
		ios-device)
			xcrun devicectl device process launch --device "$DEVICE" --terminate-existing --console "$ID" > "$log" 2>&1 &
			bg=$! ;;
		android)
			$ADB logcat -b main -c 2>/dev/null || true
			total=$($ADB shell am start -W -n "$ACTIVITY" | tr -d '\r' | awk '/TotalTime/{print $2}') ;;
	esac
	while [ $SECONDS -lt $deadline ]; do
		if [ "$PLATFORM" = "android" ]; then
			$ADB logcat -d -s TelepathicBench:I | tr -d '\r' > "$log"
		fi
		grep -aq "\[bench\] startup-ms" "$log" && break
		# devicectl prints this line when the app exits (crash or watchdog). Do not wait for the timeout.
		grep -aq "^App terminated" "$log" && break
		sleep 0.1
	done
	if [ -n "$bg" ]; then kill "$bg" 2>/dev/null || true; wait "$bg" 2>/dev/null || true; fi
	echo "$total"
}

mark() { tr -d '\r' < "$1" | grep -a "\[trace\]" | grep -E "ms  $2\$" | head -1 | sed -E 's/.*\[trace\] *([0-9]+) ms.*/\1/' || true; }

echo "run,main_ms,mauiapp_built_ms,mainpage_ctor_ms,first_frame_ms,android_total_time_ms" > "$CSV"
for i in $(seq 0 "$RUNS"); do
	# With the screen off, Android does not draw the activity: first-frame takes seconds and TotalTime is empty.
	# Wake the screen and dismiss the lock screen before the settle time. A wake key does not reset the screen
	# timeout when the screen is on, so also send a Shift key: it does nothing in the UI but counts as user activity.
	# This does not unlock a device that has a secure lock screen.
	[ "$PLATFORM" = "android" ] && $ADB shell 'input keyevent KEYCODE_WAKEUP; wm dismiss-keyguard; input keyevent KEYCODE_SHIFT_LEFT' >/dev/null
	stop_app; sleep 2
	LOG="$OUT/logs/$LABEL-$i.log"
	TOTAL=$(launch "$LOG")
	MAIN=$(mark "$LOG" "Main"); [ -z "$MAIN" ] && MAIN=$(mark "$LOG" "MainApplication ctor")
	BUILT=$(mark "$LOG" "MauiApp built"); CTOR=$(mark "$LOG" "MainPage ctor"); FF=$(mark "$LOG" "first-frame")
	if [ -z "$FF" ] && grep -aq "^App terminated" "$LOG"; then
		echo "run $i: the app exited before the first frame ($(grep -a "^App terminated" "$LOG" | head -1)). See $LOG and the crash report on the device."
	elif [ -z "$FF" ]; then
		echo "run $i: no [bench] output in ${TIMEOUT_S}s. Was the app built with -p:StartupTrace=true? See $LOG"
	fi
	[ "$PLATFORM" = "android" ] && [ -z "$TOTAL" ] && echo "run $i: am start -W gave no TotalTime. Is the screen off or the device locked? This run is not valid."
	# Run 0 is a warm-up after install and is not counted.
	[ "$i" -gt 0 ] && echo "$i,$MAIN,$BUILT,$CTOR,$FF,$TOTAL" >> "$CSV"
	printf "%s run %2d%s: main %5s ms  first frame %5s ms%s\n" "$LABEL" "$i" "$([ "$i" -eq 0 ] && echo ' (warm-up)')" "${MAIN:-NA}" "${FF:-NA}" "${TOTAL:+  am TotalTime $TOTAL ms}"
done
stop_app

python3 - "$CSV" "$LABEL" "$ENV_INFO" <<'EOF'
import csv, statistics, sys
path, label, env = sys.argv[1:4]
rows = list(csv.DictReader(open(path)))
print(f"\n== {label} ({env}), {len(rows)} runs")
for col in ["main_ms", "mauiapp_built_ms", "mainpage_ctor_ms", "first_frame_ms", "android_total_time_ms"]:
    v = [float(r[col]) for r in rows if r[col]]
    if v:
        print(f"{col:24} median {statistics.median(v):7.0f}  min {min(v):7.0f}  max {max(v):7.0f}")
EOF
echo "CSV: $CSV"
