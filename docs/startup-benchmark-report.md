# Telepathic startup on real devices: .NET 10, .NET 11, and Skia

Date: 2026-12-09 (first version: 2026-12-08). Branch: `davidortinau-net11-skia-migration`.

This report compares the cold-start time and the look of three builds of Telepathic on three phones. The procedure, the full tables, and the build steps are in [startup-benchmark.md](startup-benchmark.md).

> **After this report (2026-12-09):** the app was changed. It now follows the system theme, keeps its content out of the side rail on all pages, and has more fixes for the Skia build. The screenshots below are from before those changes. See "Changes after the measurements" in [startup-benchmark.md](startup-benchmark.md) and the findings for the Skia backend in [skia-backend-report.md](skia-backend-report.md).

> **Newer measurements (2026-12-11):** Shiny Skia 0.2.3 and two more drawn backends, Impeller and Microsoft.Maui.Graphics, on the same three phones, with the app as it is after the changes above: [drawn-backends-benchmark-report.md](drawn-backends-benchmark-report.md).

## Changes in this version

- **The Shiny Skia packages are updated** from 0.1.0-dev (commit `4eca507`) to 0.2.0-dev (commit `ac77a6f`, tag `skia-v0.2.0-beta`). The update has fixes for the visual differences and the Android startup cost that the first version of this report showed.
- **All numbers and screenshots are new (2026-12-09)**, for all builds on all three phones. The 2026-12-08 numbers cannot be compared directly with the new ones: the Galaxy S24 installed an OS update in the night (Android 14 to Android 15), the Pixel 8 was slower on 2026-12-09 for the builds that did not change, and the iPhone was a little faster.
- The Skia 0.1.0 screenshots stay in the report as "before" pictures.

## Summary

- **.NET 11 is faster than .NET 10 on all three phones.** The gain is 5% on the iPhone and 21% to 28% on Android.
- **Skia is the fastest build on all three phones.**
  - iPhone: 232 ms against 548 ms for .NET 11 native (58% faster). It is the only build that is well below the 600 ms target.
  - Galaxy S24: 678 ms against 774 ms (12% faster).
  - Pixel 8: 818 ms against 1,204 ms (32% faster).
- **The 0.2.0 update made Skia faster on Android and did not change the iPhone.** With 0.1.0, Skia was 1% (Galaxy S24) and 18% (Pixel 8) faster than .NET 11 native. No Android build meets the 600 ms target.
- **Skia 0.2.0 looks almost the same as native on all three phones.** The update corrected the upper-case titles, the bold section titles, the add button, the tag labels, the Android status bar, and the flyout. The title bar is the largest difference that stays. The screenshots below show this.
- **On the iPhone, Skia 0.2.0 now draws below the system rail, as native does.** Skia 0.1.0 kept the content inside the safe area.
- **The native iOS builds did not start on the test iPhone before a fix.** The cause was a layout that did not end, in a Syncfusion chart legend. The fix is in this branch.

## What was measured

Each number is the median of 10 cold starts, in milliseconds from the OS process start to the first frame. All builds are Release builds with the startup trace (`-p:StartupTrace=true`).

| Build | What it is |
|---|---|
| .NET 10 native | The baseline commit (`fcbee09`): .NET MAUI 10 with native controls |
| .NET 11 native | `src/Telepathic`: .NET MAUI 11 with native controls |
| .NET 11 Skia | `src/Telepathic.Skia.iOS` and `src/Telepathic.Skia.Android`: the same app sources, drawn by the [Shiny MAUI Skia backend](https://shinylib.net/mauiplatforms/skia/), version 0.2.0-dev |

| Phone | OS |
|---|---|
| iPhone (iPhone19,4) | iOS 27.3 (24C5058a) |
| Samsung Galaxy S24 (SM-S921U1) | Android 15 |
| Google Pixel 8 | Android 17 |

## Results

First frame, median ms (minimum–maximum), 2026-12-09:

| Build | iPhone | Galaxy S24 | Pixel 8 |
|---|---|---|---|
| .NET 11 Skia 0.2.0 | **232** (230–235) | **678** (668–681) | **818** (804–835) |
| .NET 11 native | 548 (546–557) | 774 (766–799) | 1,204 (1,198–1,319) |
| .NET 10 native | 574 (569–577) | 1,070 (1,053–1,085) | 1,516 (1,490–1,551) |

Skia 0.1.0 and 0.2.0, with the native build of the same day as the reference:

| Phone | Skia 0.1.0 (2026-12-08) | .NET 11 native (2026-12-08) | Skia 0.2.0 (2026-12-09) | .NET 11 native (2026-12-09) |
|---|---|---|---|---|
| iPhone | 255 and 231 (two sets) | 586 | 232 | 548 |
| Galaxy S24 | 750 (Android 14) | 756 (Android 14) | 678 (Android 15) | 774 (Android 15) |
| Pixel 8 | 910 | 1,116 | 818 | 1,204 |

- On the two Android phones, the native build did not change between the two days and it was slower on the second day. Thus the gain of the Skia update is not smaller than the difference between the two Skia columns (72 ms and 92 ms).
- On the iPhone, the data show no change from the update. The 0.2.0 value is in the range of the two 0.1.0 sets, and the native build was 6% faster on the second day.

Where the time goes, median ms:

| Phone | Build | First managed code | MauiApp built | MainPage constructor | First frame | Constructor to first frame |
|---|---|---|---|---|---|---|
| iPhone | .NET 11 Skia 0.2.0 | 43 | 95 | 128 | 232 | 104 |
| iPhone | .NET 11 native | 44 | 79 | 136 | 548 | 412 |
| iPhone | .NET 10 native | 80 | 106 | 164 | 574 | 410 |
| Galaxy S24 | .NET 11 Skia 0.2.0 | 113 | 173 | 247 | 678 | 431 |
| Galaxy S24 | .NET 11 native | 99 | 129 | 296 | 774 | 478 |
| Galaxy S24 | .NET 10 native | 87 | 134 | 299 | 1,070 | 771 |
| Pixel 8 | .NET 11 Skia 0.2.0 | 134 | 238 | 348 | 818 | 470 |
| Pixel 8 | .NET 11 native | 122 | 166 | 432 | 1,204 | 772 |
| Pixel 8 | .NET 10 native | 98 | 167 | 420 | 1,516 | 1,096 |

What the numbers show:

- On every phone and every build, the largest part of startup is the time from the `MainPage` constructor to the first frame: the first measure, layout, and draw of the page.
- On the iPhone, Skia does that part in 104 ms and native needs ~410 ms. That difference is almost all of the Skia gain.
- On Android, Skia 0.2.0 needs 431 ms to 470 ms for that part. With 0.1.0 it was 476 ms to 559 ms. It is still more than four times the iPhone value, and near the native value on the Galaxy S24. The Shiny notes for 0.2.0 say that ~1,400 methods are still compiled at startup (generic types, Android binding methods, and the app's own assemblies) and that a startup profile for a Skia app is the next step.
- On Android, the .NET 10 to .NET 11 gain is in that same part (771 ms to 478 ms on the Galaxy S24).

Notes on the numbers:

- .NET 10 on Android is the Mono runtime with profiled AOT, the default of .NET 10. The .NET 11 Android builds use CoreCLR with ReadyToRun.
- The .NET 10 iPhone build is not the baseline commit as it is. It has a scene delegate (iOS 27 stops an app that has none) and the launch fix that this report describes below.
- The Skia 0.2.0 heads have the splash screen of the native head and, on Android, its theme (`Maui.SplashTheme` and the app's `colors.xml`). The 0.1.0 heads had no splash screen.
- For Skia, the first-frame mark is the first sized layout of the page plus one dispatcher turn, as for native. On Android, the OS value (`am start -W` TotalTime) agrees with the mark on the Galaxy S24 (675 ms) and is 30 ms later on the Pixel 8 (848 ms): the 0.2.0 host holds the splash screen until Skia has drawn its first frame.
- On the iPhone, the first Skia set after the install was not stable (305 ms, 231–369) and is not in the table. The two sets after it gave 232 ms and 235 ms.
- The Android rows are the last set of 10 runs for each build. Each build had two to four sets on 2026-12-09. The medians of the sets agree to 3 ms (Skia, Galaxy S24), 9 ms (Skia, Pixel 8), 16 ms (.NET 11 native, Galaxy S24), and 85 ms (.NET 11 native, Pixel 8: 1,199 ms to 1,284 ms). All sets are in [startup-benchmark.md](startup-benchmark.md).

## What the builds look like

All screenshots are the main page a few seconds after a cold start, with the seed data, in dark mode. They are from 2026-12-09, but the "before" pictures of Skia 0.1.0 are from 2026-12-08.

### iPhone

<table>
<tr><th>.NET 10 native</th><th>.NET 11 native</th><th>.NET 11 Skia 0.2.0</th><th>Before: Skia 0.1.0</th></tr>
<tr>
<td><img src="images/startup-report/ios-net10-native.png" width="220" alt=".NET 10 native on the iPhone"></td>
<td><img src="images/startup-report/ios-net11-native.png" width="220" alt=".NET 11 native on the iPhone"></td>
<td><img src="images/startup-report/ios-net11-skia.png" width="220" alt="Skia 0.2.0 on the iPhone"></td>
<td><img src="images/startup-report/ios-skia-0.1.0.png" width="220" alt="Skia 0.1.0 on the iPhone"></td>
</tr>
</table>

This iPhone shows its status items (clock, battery, and others) in a rail on the right edge of the screen, not at the top. In portrait, the safe area has an inset of 84 pt on the right.

- **.NET 10 and .NET 11 native look the same.**
- **Native draws below the rail.** The page sets `SafeAreaEdges="None"`, so the content uses the full width. The legend of the chart shows only its dots, and the rail is on top of the right edge of the chart card. The system puts the flyout button below the rail as a round button.
- **Skia 0.2.0 does the same as native.** It now applies `SafeAreaEdges` as .NET MAUI does, so the content uses the full width and goes below the rail. The cards, the text, the tags, and the add button are in the same positions as in native.
- **Two differences stay.** Skia draws its own title bar at the top, with the flyout button at the top left, where native has the round button below the rail. And Skia shows the legend labels: the rail covers a part of the first one.
- **Skia 0.1.0 stayed inside the safe area.** All content was to the left of the rail, and the area below the rail was empty.

### Android: Pixel 8

<table>
<tr><th>.NET 11 native</th><th>.NET 11 Skia 0.2.0</th><th>Before: Skia 0.1.0</th></tr>
<tr>
<td><img src="images/startup-report/android-pixel8-native.png" width="250" alt=".NET 11 native on the Pixel 8"></td>
<td><img src="images/startup-report/android-pixel8-net11-skia.png" width="250" alt="Skia 0.2.0 on the Pixel 8"></td>
<td><img src="images/startup-report/android-pixel8-skia-0.1.0.png" width="250" alt="Skia 0.1.0 on the Pixel 8"></td>
</tr>
</table>

There is no .NET 10 screenshot: on 2026-12-08, the .NET 10 and .NET 11 native captures on this phone were identical in every pixel.

### Android: Galaxy S24

<table>
<tr><th>.NET 11 native</th><th>.NET 11 Skia 0.2.0</th></tr>
<tr>
<td><img src="images/startup-report/android-s24-net11-native.png" width="250" alt=".NET 11 native on the Galaxy S24"></td>
<td><img src="images/startup-report/android-s24-net11-skia.png" width="250" alt="Skia 0.2.0 on the Galaxy S24"></td>
</tr>
</table>

With 0.1.0, the status bar on this phone was dark with dark icons. With 0.2.0, it has the app's color and the icons are easy to read.

### Android: flyout menu (Pixel 8)

<table>
<tr><th>.NET 11 native</th><th>.NET 11 Skia 0.2.0</th><th>Before: Skia 0.1.0</th></tr>
<tr>
<td><img src="images/startup-report/android-pixel8-net11-native-flyout.png" width="250" alt="Flyout of the native build on the Pixel 8"></td>
<td><img src="images/startup-report/android-pixel8-net11-skia-flyout.png" width="250" alt="Flyout of the Skia 0.2.0 build on the Pixel 8"></td>
<td><img src="images/startup-report/android-pixel8-skia-0.1.0-flyout.png" width="250" alt="Flyout of the Skia 0.1.0 build on the Pixel 8"></td>
</tr>
</table>

### Differences between Skia and native

The Skia builds use the same XAML and the same page models. The table shows each difference that the first version of this report found, and its state with Skia 0.2.0.

| Area | Native | Skia 0.1.0 | Skia 0.2.0 |
|---|---|---|---|
| Chart | Syncfusion radial bar chart | The same. Custom Skia handlers in the app draw the Syncfusion content. | The same. On Android, the legend rows are a little farther apart than in native. On the iPhone, Skia shows the legend labels and native shows only the dots. |
| Project titles | Upper case (`TextTransform`) | Mixed case: the transform was not applied | Corrected: upper case |
| Section titles on iOS ("Projects", "Tasks") | Bold | Regular weight, and the letters were closer together | Corrected |
| Tag labels on iOS ("work", "personal") | In the middle of the tag | Near the top of the tag | Corrected |
| Line breaks in card text | The platform's text layout | Different line breaks in some cards | The same as native on the iPhone. On Android, the first card has three lines of text, and native has four. |
| Add button (round, bottom right) | At the bottom right corner, thin plus sign | Higher on the page, larger plus sign | Corrected on the iPhone and the Galaxy S24. On the Pixel 8 the button is ~23 dp higher than in native. |
| Android status bar | The app's orange color | The page background. On the Galaxy S24 the icons were dark on a dark bar. | Corrected: orange, and the icons are easy to read. The orange is a little darker than in native (`colorPrimaryDark`). |
| iPhone with a side inset | Content goes below the system rail | Content stayed inside the safe area | The same as native: content goes below the rail |
| Title bar | The platform's bar. On this iPhone: a title, and a round flyout button below the rail. | A bar that Skia draws | A bar that Skia draws, with the flyout button at the top left. On Android, the title is nearer to the button than in native, and there is a thin line below the bar. |
| Flyout: selected item (Android) | Grey row, full width | Purple rounded shape (Material style) | Corrected: grey row, full width |
| Flyout: text (Android) | Heavier weight | Regular weight | Corrected |
| Flyout: emoji ("🧠 Memory Debug") | Color emoji | One-color glyph | Corrected: color emoji |
| Flyout: width (Android) | 336 dp | Narrower (300 dp) | Corrected |
| Flyout and status bar (Android) | The flyout goes below the status bar, which becomes dark | The status bar had the page background color | The status bar keeps its orange color above the flyout |

Only the main page on the three phones and the flyout on the Pixel 8 were examined. Other pages, the flyout on the iPhone, touch input, text entry, and accessibility were not tested in the Skia builds.

## The iOS launch problem and its fix

Before the fix, iOS stopped the two native builds 10 s to 20 s after launch on this iPhone (scene-create watchdog, `0x8BADF00D`). The Skia build was not affected.

- The legend of the chart is a `ScrollView` that the Syncfusion control makes. It is at the right edge of the chart, and 54 pt of its 79 pt width were inside the 84 pt inset of the rail.
- .NET MAUI's safe area handling made the `ScrollView` narrower by the inset. The narrower view was outside the inset, so the next measure gave it the full width again. The layout changed between the two widths approximately 3,700 times each second, and the first layout pass did not complete.
- .NET 10 and .NET 11 do the same. It is not a .NET 11 regression. It does not occur on an iPhone without a left or right inset in portrait.

The fix is in `src/Telepathic/MauiProgram.cs`: a `ScrollView` whose parent is a Syncfusion type gets `SafeAreaEdges = None`.

One problem stays open on this iPhone, for the native builds and now also for Skia 0.2.0: the page draws below the rail (see the iPhone screenshots). To correct that, the page must keep its content inside the left and right safe area insets. That is a design decision for the app and it is not changed here.

## Limits of this report

- One device of each model, and 10 runs for each set.
- The numbers of the two days cannot be compared directly (OS update on the Galaxy S24, a slower Pixel 8 and a faster iPhone on the second day). Compare builds only inside one day.
- The iPhone runs iOS 27.3, which is a beta build.
- The Shiny Skia packages are a development build from source: 0.2.0-dev (commit `ac77a6f`). The packages are not on nuget.org.
- The first frame is measured in the app (see "Notes on the numbers"). It is not measured with a camera.
- A known issue in the handoff document ("On Android .NET 11, the flyout items look blank") did not occur in the Release build on the Pixel 8: the flyout screenshot shows the items.

## Files

| File | Content |
|---|---|
| [startup-benchmark.md](startup-benchmark.md) | Procedure, build commands, full result tables, device notes |
| [handoff-startup-benchmark.md](handoff-startup-benchmark.md) | Prerequisites for another machine |
| `scripts/startup-bench.sh` | The benchmark script |
| `src/Telepathic.Skia.iOS`, `src/Telepathic.Skia.Android` | The Skia heads |
