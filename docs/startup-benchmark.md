# Startup benchmark

To continue this work on another machine, read `docs/handoff-startup-benchmark.md` first. It lists the prerequisites.

For a summary of the device results with screenshots of each build, read [startup-benchmark-report.md](startup-benchmark-report.md).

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

# Android, .NET 11 Skia head (package com.simplyprofound.telepathic.skia). Needs Platform.Maui.Skia.Android in LocalNuGets.
dotnet build src/Telepathic.Skia.Android -c Release -f net11.0-android -p:StartupTrace=true
```

Output:

- iOS: `src/<project>/bin/Release/net11.0-ios/<rid>/<name>.app`
- Android: `src/Telepathic/bin/Release/net11.0-android/com.simplyprofound.telepathic-Signed.apk`
- Android Skia: `src/Telepathic.Skia.Android/bin/Release/net11.0-android/com.simplyprofound.telepathic.skia-Signed.apk` (use `--id com.simplyprofound.telepathic.skia`)

To build the `Platform.Maui.Skia.Android` package, use the steps in `docs/handoff-startup-benchmark.md` with `Platform.Maui.Skia.Android` added to the list of projects.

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
- On Android, it wakes the screen and dismisses the lock screen before each launch. With the screen off, Android does not draw the activity: `first-frame` takes ~9 s and `am start -W` gives no TotalTime. A device with a secure lock screen (PIN, pattern) must be unlocked by hand and must stay unlocked.
- On an iOS device, the phone must be unlocked. If the app exits before the first frame, the script reports the signal and goes to the next run. Read the crash report on the device (`xcrun devicectl device info files --device <id> --domain-type systemCrashLogs`).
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

## Results on devices (2026-12-08, 10 runs, median ms)

Host: Xcode 27.2 (27B52), .NET SDK 11.0.100. All builds are Release with `-p:StartupTrace=true`.

Summary, first frame:

| Build | iPhone (iPhone19,4) | Galaxy S24 | Pixel 8 |
|---|---|---|---|
| .NET 11 Skia | 255 | 750 | 910 |
| .NET 11 native | 586 | 756 | 1,116 |
| .NET 10 native | 612 | 1,069 (Mono) | 1,356 (Mono) |

### iPhone (iPhone19,4, iOS 27.3 build 24C5058a, USB)

| Build | Main | MauiApp built | MainPage ctor | First frame (min–max) |
|---|---|---|---|---|
| .NET 11 Skia | 42 | 100 | 136 | 255 (251–263) |
| .NET 11 native | 45 | 84 | 147 | 586 (576–619) |
| .NET 10 native | 82 | 112 | 180 | 612 (595–650) |

- The Skia build and the .NET 11 native build meet the 600 ms target. The .NET 11 native build has little margin.
- The three rows are from one session. An earlier set of the Skia build on the same day gave 231 ms (226–233).
- The native builds use ~440 ms from `MainPage ctor` to the first frame. The Skia build uses ~120 ms.
- The .NET 10 row is not the baseline commit as it is. It has two changes that are only in the worktree (see below).

#### The native builds did not start on this phone before a fix

Before the fix in `MauiProgram.cs`, iOS stopped the two native builds at launch with `0x8BADF00D` (scene-create watchdog, 10 s to 20 s). The cause:

- In portrait, this phone has a safe area inset of 84 pt on the right edge (window 466 × 678 pt, safe area insets: top 0, bottom 34, right 84). Other iPhones have no left or right inset in portrait.
- The legend of the Syncfusion chart on `MainPage` (`Placement="Right"`) is a `ScrollView` that Syncfusion makes and arranges. It was 79 pt wide and 54 pt of it were inside the right inset.
- MAUI's safe area handling made this `ScrollView` narrower by the inset (25 pt). The narrower view was then outside the inset, so the next measure gave 79 pt again. The layout changed between these two widths ~3,700 times each second and the first layout pass did not complete.
- It is not a .NET 11 regression. .NET 10 (MAUI 10.0.110) does the same.

The fix sets `SafeAreaEdges = None` on a `ScrollView` whose parent is a Syncfusion type (`ScrollViewHandler.Mapper.AppendToMapping` in `MauiProgram.cs`, iOS and Mac Catalyst). The legend is now arranged at its full width. On this phone, part of the legend can be inside the right inset.

To find a loop like this one: each stop by the watchdog writes a crash report with the stack of the main thread (`xcrun devicectl device info files --device <id> --domain-type systemCrashLogs`, then `device copy from`). Stacks that are always in `UIScrollView setBounds:` → `_notifyAdjustedContentInsetDidChange` below one `layoutSublayersOfLayer:` show a layout that does not converge.

#### Changes to the .NET 10 baseline for iOS 27 (worktree only)

- The baseline (`fcbee09`) has no scene delegate. Built with Xcode 27.2, it stops at launch on iOS 27 with SIGTRAP in `_UIApplicationEvaluateRuntimeIssueForNoSceneLifecycleAdoption`. Copy `Platforms/iOS/SceneDelegate.cs` and the `UIApplicationSceneManifest` entry of `Info.plist` from the .NET 11 branch into the worktree, and delete `obj/Release/net10.0-ios` before the build.
- Add the `ScrollView` fix from `MauiProgram.cs` to the worktree.

#### Build notes for this phone

- A different team's `com.simplyprofound.telepathic` is installed on the phone, so the native builds used `-p:ApplicationId=com.simplyprofound.telepathic.bench` (.NET 11) and `...bench10` (.NET 10), with the same value for `--id`.
- The builds were signed with a wildcard development profile. A wildcard profile cannot have the HealthKit entitlement, so the builds used `-p:CodesignEntitlements=<empty plist>`. Startup does not use HealthKit.

### Android

| Build | Device | MainApplication ctor | MauiApp built | MainPage ctor | First frame (min–max) | `am start -W` TotalTime |
|---|---|---|---|---|---|---|
| .NET 11 Skia (CoreCLR, ReadyToRun) | Galaxy S24 (SM-S921U1), Android 14 | 108 | 192 | 274 | 750 (743–755) | 742 |
| .NET 11 native (CoreCLR, ReadyToRun) | Galaxy S24 | 102 | 132 | 292 | 756 (750–772) | 764 |
| .NET 10 native, Mono | Galaxy S24 | 86 | 134 | 286 | 1,069 (1,058–1,096) | 950 |
| .NET 10 native, CoreCLR without ReadyToRun | Galaxy S24 | 156 | 246 | 652 | 1,694 (1,691–1,709) | 1,540 |
| .NET 11 Skia (CoreCLR, ReadyToRun) | Pixel 8, Android 17 | 122 | 244 | 351 | 910 (900–993) | 887 |
| .NET 11 native (CoreCLR, ReadyToRun) | Pixel 8 | 116 | 156 | 396 | 1,116 (1,045–1,148) | 1,122 |
| .NET 10 native, Mono | Pixel 8 | 94 | 160 | 404 | 1,356 (1,310–1,425) | 1,295 |
| .NET 10 native, CoreCLR without ReadyToRun | Pixel 8 | 192 | 310 | 864 | 2,178 (2,105–2,242) | 2,082 |

- No Android build meets the 600 ms target.
- .NET 11 native is 18% faster than .NET 10 Mono on the Pixel 8 and 29% faster on the Galaxy S24.
- Skia is 18% faster than .NET 11 native on the Pixel 8. On the Galaxy S24 the two are equal (750 and 756 ms). On the iPhone, Skia is more than two times as fast as native. On Android, the Skia build uses ~480 ms (Galaxy S24) to ~560 ms (Pixel 8) from `MainPage ctor` to the first frame, against ~120 ms on the iPhone. The cause is not known. That part of startup is the first thing to examine in the Skia Android build.
- The Skia Android head (`src/Telepathic.Skia.Android`) is new. The main page draws correctly on the Pixel 8. Other pages and input were not tested. The Shiny notes for the tested commit (`4eca507`) say that Release builds of the Android host were not tried before, and that it was tested with Mono only. This head uses CoreCLR, as the native head does.
- For the Skia builds, `first-frame` is the first sized layout of `MainPage` plus one dispatcher turn, as for the native builds. The GPU frame can be on screen one or two display refreshes later. On Android, `am start -W` TotalTime agrees with the mark.
- The .NET 10 baseline sets `UseMonoRuntime=false` for Android. With the .NET 11 SDK, that build fails in Crossgen (`Target OS 'android' is not supported`). There are two .NET 10 rows for this reason: `-p:UseMonoRuntime=true` (Mono with profiled AOT, the default runtime of .NET 10) and `-p:PublishReadyToRun=false` (CoreCLR as in the project file, but JIT only). Delete `obj/Release/net10.0-android` when you change between them.
- The results repeat. A second pass (install, 10 runs) gave: .NET 10 Mono 1,066 and 1,072 ms (Galaxy S24), 1,364 and 1,358 ms (Pixel 8); .NET 11 native 774 ms (Galaxy S24), 1,138 ms (Pixel 8); .NET 11 Skia 750 ms two times (Galaxy S24).
- One set is not in the table: the first set on the Galaxy S24, immediately after the first install of the package and a wake from sleep, gave 1,218 ms for .NET 11 native. Do one set and discard it after the first install on a device.
