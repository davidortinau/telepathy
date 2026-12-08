# Startup benchmark

To continue this work on another machine, read `docs/handoff-startup-benchmark.md` first. It lists the prerequisites.

This procedure measures the cold-start time of Telepathic on the iOS simulator, an iOS device, or an Android device or emulator. Use it to compare .NET 11 native, .NET 11 Skia (Shiny MAUI Skia), and .NET 10 native.

## What the benchmark measures

When you build with `-p:StartupTrace=true`, the app records marks in `Telepathic.Diagnostics.StartupTrace`. All times are in milliseconds from the OS process start, so they include the time before managed code runs (dyld, runtime init).

| Mark | Location |
|---|---|
| `Main` (iOS) / `MainApplication ctor` (Android) | First managed code |
| `CreateMauiApp`, `MauiApp built` | `MauiProgram.cs` |
| `MainPage ctor` | `Pages/MainPage.xaml.cs` |
| `first-frame` | First `SizeChanged` with `Width > 0` on `MainPage`, then one dispatcher turn |

- iOS: the process start time comes from `sysctl(KERN_PROC_PID)`.
- Android: the start time comes from `Process.StartRequestedElapsedRealtime` (API 33+) or `Process.StartElapsedRealtime`. On Android, `first-frame` agrees with `am start -W` TotalTime to within ~50 ms.

Without `StartupTrace=true`, the calls compile away (`[Conditional("STARTUP_TRACE")]`).

## Build

Use a Release build for all measurements. Run the commands from the repository root.

```bash
# iOS simulator, .NET 11 native (the default simulator Release build: dylib libxamarin, not trimmed)
dotnet build src/Telepathic -c Release -f net11.0-ios -r iossimulator-arm64 -p:StartupTrace=true

# iOS simulator, close to a device build (static libxamarin + trimmed)
rm -rf src/Telepathic/obj/Release/net11.0-ios/iossimulator-arm64   # a stale obj folder breaks the static link
dotnet build src/Telepathic -c Release -f net11.0-ios -r iossimulator-arm64 -p:StartupTrace=true \
  -p:_LibXamarinLinkMode=static -p:MtouchLink=SdkOnly

# iOS simulator, .NET 11 Skia head (bundle id com.simplyprofound.telepathic.skia). Add the same -p options for static + trimmed.
dotnet build src/Telepathic.Skia.iOS -c Release -f net11.0-ios -r iossimulator-arm64 -p:StartupTrace=true

# iOS device (static + trimmed by default). Set the signing values for your team.
dotnet build src/Telepathic -c Release -f net11.0-ios -r ios-arm64 -p:StartupTrace=true \
  -p:CodesignKey="Apple Development: ..." -p:CodesignProvision="..."

# Android device or emulator
dotnet build src/Telepathic -c Release -f net11.0-android -p:StartupTrace=true
```

Output:

- iOS: `src/<project>/bin/Release/net11.0-ios/<rid>/<name>.app`
- Android: `src/Telepathic/bin/Release/net11.0-android/com.simplyprofound.telepathic-Signed.apk`

### .NET 10 baseline

Commit `fcbee09` is the .NET 10 baseline. Create a worktree from it and cherry-pick the commit that adds `StartupTrace`. Then build with `-f net10.0-ios` or `-f net10.0-android`.

```bash
git worktree add --detach ../telepathic-net10 fcbee09
cd ../telepathic-net10 && git cherry-pick -n 17c26b7
# The Skia head does not exist on .NET 10. Drop its conflicting files:
git rm -q --cached src/Telepathic.Skia.iOS/Program.cs src/Telepathic.Skia.iOS/Telepathic.Skia.iOS.csproj
rm -rf src/Telepathic.Skia.iOS
```

The .NET 10 iOS SDK requires Xcode 26.0. If the Mac has a later Xcode, add `-p:ValidateXcodeVersion=false`.

For Android, the script also records `am start -W` TotalTime, which does not need the trace.

## Run

```bash
scripts/startup-bench.sh --platform ios-sim|ios-device|android --app <.app or .apk> \
  [--id <bundle id>] [--device <udid or adb serial>] [--runs 10] [--label name] [--out bench-results]
```

- The script installs the app, then does `--runs` cold launches plus one warm-up launch that it does not count.
- Before each launch, it stops the app. It never uninstalls the app and never clears app data, so it is safe on a personal device.
- It writes `<out>/<label>.csv` and a log for each run in `<out>/logs/`, and prints the median, min, and max for each mark.
- Use `--no-install` to measure an app that is already installed.

Find the device IDs:

```bash
xcrun simctl list devices booted     # iOS simulator UDID
xcrun devicectl list devices         # iOS device identifier
adb devices                          # Android serial
```

Examples:

```bash
scripts/startup-bench.sh --platform ios-device --device <id> \
  --app src/Telepathic/bin/Release/net11.0-ios/ios-arm64/Telepathic.app --label net11-native-iphone
scripts/startup-bench.sh --platform android --device <serial> \
  --app src/Telepathic/bin/Release/net11.0-android/com.simplyprofound.telepathic-Signed.apk --label net11-native-pixel
```

## Rules for stable numbers

- Do not use the iOS 27.0 beta simulator. On that runtime, some system frameworks take 1.3 s to 1.5 s each to load (AuthenticationServices, MessageUI, StoreKit). On iOS 26.5 they take 100 ms to 230 ms. Use an iOS 26.x simulator or a device.
- Boot only one simulator. The script gives a warning when more than one is booted.
- Do not run builds or other heavy work at the same time. On an Android emulator on a busy host, the results can vary from 1 s to 25 s.
- Compare the simulator numbers only with other simulator numbers. A default simulator Release build is not trimmed and uses a dylib that links StoreKit. Thus it does not represent a device build. Use the static + trimmed variant for a closer match.
- Use at least 10 runs on devices.

## Results on the development Mac (iPhone 17 Pro simulator, iOS 26.5, 5 runs, median ms)

| Build | Main | MauiApp built | MainPage ctor | First frame |
|---|---|---|---|---|
| .NET 10 native, default sim Release | 587 | 622 | 705 | 1,332 |
| .NET 10 native, trimmed | 597 | 634 | 725 | 1,394 |
| .NET 11 native, default sim Release | 1,008 | 1,044 | 1,146 | 1,985 |
| .NET 11 native, static + trimmed | 417 | 453 | 540 | 1,138 |
| .NET 11 Skia, default sim Release | 753 | 815 | 879 | 1,037 |
| .NET 11 Skia, static + trimmed | 432 | 489 | 552 | 714 |

The native build uses ~600 ms from `MainPage ctor` to first frame. The Skia build uses ~160 ms. That part of startup is the next target for the native build.
