# Handoff: startup benchmark on real devices

This document is for the person or agent that continues the startup benchmark on a different Mac with real iOS and Android devices. Read `docs/startup-benchmark.md` for the full build and run procedure.

## Goal

Measure cold-start time on real devices for these builds, and compare them:

1. .NET 10 native (baseline, commit `fcbee09`)
2. .NET 11 native
3. .NET 11 Skia (Shiny MAUI Skia: `src/Telepathic.Skia.iOS` and `src/Telepathic.Skia.Android`)

The target is a first frame at approximately 600 ms or less.

## Current state

Branch: `davidortinau-net11-skia-migration`

| Commit | Content |
|---|---|
| `fcbee09` | .NET 10 baseline |
| `abf673e` | .NET 11 upgrade. Runs on Mac Catalyst, Android, and iOS. |
| `429c0b4` | Shiny Skia iOS head (`src/Telepathic.Skia.iOS`) with Syncfusion Skia handlers |
| `17c26b7` | Opt-in startup trace (`-p:StartupTrace=true`), `scripts/startup-bench.sh`, `docs/startup-benchmark.md` |
| `ff4ca45` | .NET 10 baseline steps and results in the doc |

### Findings so far (iOS simulator only)

- The first benchmarks (3–4 s) are not valid. They ran on the iOS 27.0 beta simulator. On that runtime, AuthenticationServices, MessageUI, and StoreKit take 1.3–1.5 s each to load. On iOS 26.5 they take 100–230 ms.
- A default simulator Release build is not trimmed and uses a dylib libxamarin that links StoreKit. Device builds are trimmed and use static linking. Use `-p:_LibXamarinLinkMode=static -p:MtouchLink=SdkOnly` on the simulator to get close to a device build.
- iOS 26.5 simulator, median first frame: .NET 10 native 1,332 ms; .NET 11 native (static + trimmed) 1,138 ms; .NET 11 Skia (static + trimmed) 714 ms.
- The native build uses ~600 ms from `MainPage ctor` to first frame. Skia uses ~160 ms. That is the next optimization target.

### Not verified

- The `ios-device` path of the script. The commands `xcrun devicectl device install app` and `xcrun devicectl device process launch --terminate-existing --console` are not tested. It is possible that `--console` does not return the app's `Console.WriteLine` output on all Xcode versions. If no `[bench]` line appears, read the run log in `<out>/logs/`.
- Android on a quiet host. The emulator run worked end to end and the `first-frame` mark agreed with `am start -W` TotalTime to ~50 ms. But the development Mac was under heavy load, so the times (1.1–25 s) are not useful.

## Prerequisites on the other machine

### Hardware

- A Mac with Apple silicon (iOS builds need macOS and Xcode).
- An iPhone in Developer Mode, connected by USB or on the same network, and trusted by the Mac.
- An Android phone with USB debugging on. Android 13 (API 33) or later is best, because the trace then uses `Process.StartRequestedElapsedRealtime`.

### Tools

| Tool | Version used | Notes |
|---|---|---|
| .NET SDK | 11.0.100 | `global.json` is not used. Workload set 11.0.100.1. |
| Workloads | `maui` 11.0.0, `macos` 27.2.11039 | `dotnet workload install maui` (includes ios, maccatalyst, android) |
| iOS SDK pack | Microsoft.iOS.Sdk.net11.0_27.2 27.2.11039 | Installed by the workload |
| Xcode | 27.2 (27B52) | The .NET 11 iOS SDK requires it. Run `sudo xcode-select -s` to select it. |
| .NET 10 iOS SDK | 26.0.11017 | Needed only for the .NET 10 baseline. It requires Xcode 26.0. With a later Xcode, add `-p:ValidateXcodeVersion=false`. |
| Android SDK | Platform for API 37 (Microsoft.Android.Ref.37) | Plus `platform-tools` (`adb`). `adb` must be on `PATH`. |
| Java | OpenJDK 21.0.6 | For the Android build |
| `bash`, `python3`, `awk`, `sort` | macOS defaults | The benchmark script uses them |
| `git` | any | For the .NET 10 worktree |

Optional:

- `maui` CLI (MAUI DevFlow, `~/.dotnet/tools/maui`) for interactive debugging of Debug builds. The benchmark does not need it.

### NuGet packages and feeds

`NuGet.Config` (repository root) has two sources:

1. `packagefeedproxy` (`https://packagefeedproxy.microsoft.io/nuget/v3/index.json`). This is the source for all public packages. The machine must be able to reach it (Microsoft network or VPN). If it cannot, replace it with `https://api.nuget.org/v3/index.json`.
2. `LocalNuGets` at the absolute path `/Users/davidortinau/work/LocalNuGets`. NuGet fails restore if this folder does not exist. Create the same path, or change the path in `NuGet.Config` on that machine only (do not commit the change).

The local folder must contain these packages:

| Package | Needed by | How to get it |
|---|---|---|
| `Platform.Maui.Skia`, `.iOS`, `.Android`, `.SkiaSharp` 0.2.3-dev | Skia heads | Build from source (below) |
| `Platform.Maui.Graphics`, `.iOS`, `.Android` 0.1.1-dev | Maui.Graphics heads | Build from source (below) |
| `Platform.Maui.Impeller`, `.Interop`, `.iOS`, `.Android`, `.Native.iOS`, `.Native.Android` 0.2.1-dev | Impeller heads | Build from source (below) |
| `Microsoft.Maui.DevFlow.Agent` 0.26.1-dev | Debug builds only | Copy from the development Mac. Release builds (all benchmarks) do not need it. |

To build the Shiny packages for the three drawn backends:

```bash
git clone https://github.com/shinyorg/mauiplatforms ~/work/mauiplatforms-skia
cd ~/work/mauiplatforms-skia
git checkout skia-v0.2.3-beta   # commit 7dac3e8; the tags mg-v0.1.1-beta and impeller-v0.2.1-beta are the same commit

# Impeller only: the native Impeller build that the packages are pinned to (eng/impeller/impeller.lock.json).
# The script downloads it from the shinyorg/impeller-natives release on GitHub (needs the gh CLI) and checks the SHA-256 sums.
eng/impeller/fetch-natives.sh ios android-arm64 android-arm android-x64

# The version properties give the local packages the version of the release with the label "dev".
V="-p:SkiaReleaseVersion=0.2.3-dev -p:MgReleaseVersion=0.1.1-dev -p:ImpellerReleaseVersion=0.2.1-dev"
for p in Platform.Maui.Skia.iOS Platform.Maui.Skia.Android Platform.Maui.Skia.SkiaSharp \
         Platform.Maui.Graphics.iOS Platform.Maui.Graphics.Android \
         Platform.Maui.Impeller.Interop Platform.Maui.Impeller.Native.iOS Platform.Maui.Impeller.Native.Android \
         Platform.Maui.Impeller.iOS Platform.Maui.Impeller.Android; do
  dotnet build src/$p/$p.csproj -c Release $V   # writes artifacts/nuget/*.nupkg, also for the core package of each backend
done
cp artifacts/nuget/*0.2.3-dev.nupkg artifacts/nuget/*0.1.1-dev.nupkg artifacts/nuget/*0.2.1-dev.nupkg "$LOCAL_NUGETS"/   # the LocalNuGets folder of NuGet.Config
```

The packages are also on nuget.org (`0.2.3-beta`, `0.1.1-beta`, `0.2.1-beta`). The package source of this repository (`packagefeedproxy`) does not have them, which is why this procedure builds them. On a machine that uses nuget.org, change the three version properties in `src/Telepathic.Drawn/Head.props` to the released versions and remove the three `Platform.Maui.*` patterns from the `LocalNuGets` mapping in `NuGet.Config`.

If you rebuild the packages with the same version, clear the cache first: `rm -rf ~/.nuget/packages/platform.maui.skia* ~/.nuget/packages/platform.maui.graphics* ~/.nuget/packages/platform.maui.impeller*`.

Other package versions in use: Microsoft.Maui.Controls 11.0.10, CommunityToolkit.Maui 17.0.0, Syncfusion.Maui.Toolkit 1.0.12, SkiaSharp.Views.Maui.Controls 4.159.0.

### Signing (iOS device)

- An Apple Development certificate in the keychain and a provisioning profile that matches the bundle IDs `com.simplyprofound.telepathic` and `com.simplyprofound.telepathic.skia`. If the team is different, change the bundle ID with `-p:ApplicationId=...` and pass the same ID to the script with `--id`.
- Pass `-p:CodesignKey="Apple Development: ..." -p:CodesignProvision="..."` to the build, or use automatic provisioning.

### Copilot skills (optional)

These skills were used on the development Mac. They help an agent, but the benchmark does not need them.

- `maui-devflow-debug`: build, run, and inspect the app in Debug.
- `verify-work`: runs the profiles in `.github/validation.json` if that file exists. It does not exist in this repository now.

## Safety rules

- Physical devices are production. The script only installs and launches. Never uninstall the app, never erase or reset the device, and never clear app data. A reinstall over an existing app keeps its data.
- Do not delete the `LocalNuGets` folder or other projects' simulators.
- Ask the owner before any destructive action.

## Tasks for the next machine

1. Confirm the prerequisites: `dotnet --version`, `dotnet workload list`, `xcodebuild -version`, `adb devices`, `xcrun devicectl list devices`.
2. Clone the branch and restore: `git clone -b davidortinau-net11-skia-migration git@github.com:davidortinau/telepathy.git`, then `dotnet restore src/Telepathic.sln -p:Configuration=Release` (a plain restore uses Debug and needs the DevFlow package).
3. Make sure that only one simulator is booted, and that it is not iOS 27.0 beta. Repeat one simulator result from `docs/startup-benchmark.md` to make sure the machine gives similar numbers.
4. iOS device, 10 runs each:
   - .NET 11 native (`-r ios-arm64`, Release is static + trimmed by default)
   - .NET 11 Skia (`src/Telepathic.Skia.iOS`, `--id com.simplyprofound.telepathic.skia`)
   - .NET 10 native (worktree from `fcbee09` plus cherry-pick of `17c26b7`, as in `docs/startup-benchmark.md`)
5. Android device, 10 runs each: .NET 11 native and .NET 10 native. Record both the `first-frame` mark and `am start -W` TotalTime.
6. If the `ios-device` path does not capture `[bench]` output, fix `scripts/startup-bench.sh` (for example, read the device syslog for the `[trace]` lines) and commit the fix.
7. Add the device results to the results section of `docs/startup-benchmark.md`, with the device model and OS version. Keep the CSV files out of git (`bench-results/` is in `.gitignore`).
8. If the native first frame is still above ~600 ms, look at the time from `MainPage ctor` to `first-frame`. Possible causes: the Syncfusion chart, the CollectionViews, and font loading on `MainPage`.

## Known open issues (not part of the benchmark)

- On Android .NET 11, the flyout items look blank.
- Syncfusion.Maui.Toolkit 1.0.13 is not on the proxy, so the app uses 1.0.12.
- The Skia head has some visual differences from the native build.
