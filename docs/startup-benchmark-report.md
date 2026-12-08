# Telepathic startup on real devices: .NET 10, .NET 11, and Skia

Date: 2026-12-08. Branch: `davidortinau-net11-skia-migration`.

This report compares the cold-start time and the look of three builds of Telepathic on three phones. The procedure, the full tables, and the build steps are in [startup-benchmark.md](startup-benchmark.md).

## Summary

- **.NET 11 is faster than .NET 10 on all three phones.** The gain is 4% on the iPhone and 18% to 29% on Android.
- **Skia is the fastest build on the iPhone by a large margin**: 255 ms against 586 ms for .NET 11 native. It is the only build that is well below the 600 ms target.
- **On Android, Skia gives a smaller gain or none**: 18% faster than .NET 11 native on the Pixel 8, and equal on the Galaxy S24. No Android build meets the 600 ms target.
- **The Skia builds draw the same app, with visible differences.** The layout, the chart, the cards, and the flyout are all there. Text style, some positions, and the system bars are different. The screenshots below show this.
- **The native iOS builds did not start on the test iPhone before a fix.** The cause was a layout that did not end, in a Syncfusion chart legend. The fix is in this branch.

## What was measured

Each number is the median of 10 cold starts, in milliseconds from the OS process start to the first frame. All builds are Release builds with the startup trace (`-p:StartupTrace=true`).

| Build | What it is |
|---|---|
| .NET 10 native | The baseline commit (`fcbee09`): .NET MAUI 10 with native controls |
| .NET 11 native | `src/Telepathic`: .NET MAUI 11 with native controls |
| .NET 11 Skia | `src/Telepathic.Skia.iOS` and `src/Telepathic.Skia.Android`: the same app sources, drawn by the [Shiny MAUI Skia backend](https://shinylib.net/mauiplatforms/skia/) |

| Phone | OS |
|---|---|
| iPhone (iPhone19,4) | iOS 27.3 (24C5058a) |
| Samsung Galaxy S24 (SM-S921U1) | Android 14 |
| Google Pixel 8 | Android 17 |

## Results

First frame, median ms (minimum–maximum):

| Build | iPhone | Galaxy S24 | Pixel 8 |
|---|---|---|---|
| .NET 11 Skia | **255** (251–263) | **750** (743–755) | **910** (900–993) |
| .NET 11 native | 586 (576–619) | 756 (750–772) | 1,116 (1,045–1,148) |
| .NET 10 native | 612 (595–650) | 1,069 (1,058–1,096) | 1,356 (1,310–1,425) |

Where the time goes, median ms:

| Phone | Build | First managed code | MauiApp built | MainPage constructor | First frame | Constructor to first frame |
|---|---|---|---|---|---|---|
| iPhone | .NET 11 Skia | 42 | 100 | 136 | 255 | 119 |
| iPhone | .NET 11 native | 45 | 84 | 147 | 586 | 439 |
| iPhone | .NET 10 native | 82 | 112 | 180 | 612 | 432 |
| Galaxy S24 | .NET 11 Skia | 108 | 192 | 274 | 750 | 476 |
| Galaxy S24 | .NET 11 native | 102 | 132 | 292 | 756 | 464 |
| Galaxy S24 | .NET 10 native | 86 | 134 | 286 | 1,069 | 783 |
| Pixel 8 | .NET 11 Skia | 122 | 244 | 351 | 910 | 559 |
| Pixel 8 | .NET 11 native | 116 | 156 | 396 | 1,116 | 720 |
| Pixel 8 | .NET 10 native | 94 | 160 | 404 | 1,356 | 952 |

What the numbers show:

- On every phone and every build, the largest part of startup is the time from the `MainPage` constructor to the first frame: the first measure, layout, and draw of the page.
- On the iPhone, Skia does that part in 119 ms and native needs ~435 ms. That difference is almost all of the Skia gain.
- On Android, Skia needs 476 ms to 559 ms for that part. That is at least four times the iPhone value, and near the native value on the Galaxy S24. The cause is not known. It is the first thing to examine in the Skia Android build.
- On Android, the .NET 10 to .NET 11 gain is in that same part (783 ms to 464 ms on the Galaxy S24).

Notes on the numbers:

- .NET 10 on Android is the Mono runtime with profiled AOT, the default of .NET 10. The .NET 11 Android builds use CoreCLR with ReadyToRun.
- The .NET 10 iPhone build is not the baseline commit as it is. It has a scene delegate (iOS 27 stops an app that has none) and the launch fix that this report describes below.
- For Skia, the first-frame mark is the first sized layout of the page plus one dispatcher turn, as for native. The GPU frame can be on screen one or two display refreshes later. On Android, the OS value (`am start -W` TotalTime) agrees with the mark.
- The Android results repeated in a second pass to less than 25 ms.

## What the builds look like

All screenshots are the main page a few seconds after a cold start, with the seed data, in dark mode.

### iPhone

<table>
<tr><th>.NET 10 native</th><th>.NET 11 native</th><th>.NET 11 Skia</th></tr>
<tr>
<td><img src="images/startup-report/ios-net10-native.png" width="250" alt=".NET 10 native on the iPhone"></td>
<td><img src="images/startup-report/ios-net11-native.png" width="250" alt=".NET 11 native on the iPhone"></td>
<td><img src="images/startup-report/ios-net11-skia.png" width="250" alt=".NET 11 Skia on the iPhone"></td>
</tr>
</table>

This iPhone shows its status items (clock, battery, and others) in a rail on the right edge of the screen, not at the top. In portrait, the safe area has an inset of 84 pt on the right.

- **.NET 10 and .NET 11 native look the same.**
- **Native draws below the rail.** The page sets `SafeAreaEdges="None"`, so the content uses the full width. The rail covers the legend labels of the chart (only the dots show) and the right edge of the cards. The system puts the flyout button below the rail as a round button.
- **Skia stays inside the safe area.** All content is to the left of the rail, the legend labels show, and the flyout button is at the top left in a title bar that Skia draws. The area below the rail is empty.

### Android: Pixel 8

<table>
<tr><th>.NET 10 native and .NET 11 native</th><th>.NET 11 Skia</th></tr>
<tr>
<td><img src="images/startup-report/android-pixel8-native.png" width="250" alt="Native build on the Pixel 8"></td>
<td><img src="images/startup-report/android-pixel8-net11-skia.png" width="250" alt="Skia build on the Pixel 8"></td>
</tr>
</table>

The .NET 10 and .NET 11 native screenshots are the same file: the two captures were identical in every pixel.

### Android: Galaxy S24

<table>
<tr><th>.NET 11 native</th><th>.NET 11 Skia</th></tr>
<tr>
<td><img src="images/startup-report/android-s24-net11-native.png" width="250" alt=".NET 11 native on the Galaxy S24"></td>
<td><img src="images/startup-report/android-s24-net11-skia.png" width="250" alt=".NET 11 Skia on the Galaxy S24"></td>
</tr>
</table>

### Android: flyout menu (Pixel 8)

<table>
<tr><th>.NET 11 native</th><th>.NET 11 Skia</th></tr>
<tr>
<td><img src="images/startup-report/android-pixel8-net11-native-flyout.png" width="250" alt="Flyout of the native build on the Pixel 8"></td>
<td><img src="images/startup-report/android-pixel8-net11-skia-flyout.png" width="250" alt="Flyout of the Skia build on the Pixel 8"></td>
</tr>
</table>

### Differences between Skia and native

The Skia builds use the same XAML and the same page models. These are the differences that the screenshots show:

| Area | Native | Skia |
|---|---|---|
| Chart | Syncfusion radial bar chart | The same. Custom Skia handlers in the app draw the Syncfusion content. |
| Project titles | Upper case (`TextTransform`) | Mixed case: the transform is not applied |
| Section titles on iOS ("Projects", "Tasks") | Bold | Regular weight, and the letters are closer together |
| Line breaks in card text | The platform's text layout | Different line breaks in some cards |
| Add button (round, bottom right) | At the bottom right corner, thin plus sign | Higher on the page, on top of the cards on some phones, larger plus sign |
| Tag labels on iOS ("work", "personal") | In the middle of the tag | Near the top of the tag |
| Android status bar | The app's orange color | The page background. On the Galaxy S24 the status icons are dark on a dark bar and are difficult to read. |
| Title bar | The platform's bar | A bar that Skia draws |
| Flyout: selected item | Grey row, full width | Purple rounded shape (Material style) |
| Flyout: text | Heavier weight | Regular weight |
| Flyout: emoji ("🧠 Memory Debug") | Color emoji | One-color glyph |
| iPhone with a side inset | Content goes below the system rail | Content stays inside the safe area |

Only the main page and the flyout were examined. Other pages, touch input, text entry, and accessibility were not tested in the Skia builds.

## The iOS launch problem and its fix

Before the fix, iOS stopped the two native builds 10 s to 20 s after launch on this iPhone (scene-create watchdog, `0x8BADF00D`). The Skia build was not affected.

- The legend of the chart is a `ScrollView` that the Syncfusion control makes. It is at the right edge of the chart, and 54 pt of its 79 pt width were inside the 84 pt inset of the rail.
- .NET MAUI's safe area handling made the `ScrollView` narrower by the inset. The narrower view was outside the inset, so the next measure gave it the full width again. The layout changed between the two widths approximately 3,700 times each second, and the first layout pass did not complete.
- .NET 10 and .NET 11 do the same. It is not a .NET 11 regression. It does not occur on an iPhone without a left or right inset in portrait.

The fix is in `src/Telepathic/MauiProgram.cs`: a `ScrollView` whose parent is a Syncfusion type gets `SafeAreaEdges = None`.

One problem stays open on this iPhone: the page draws below the rail (see the iPhone screenshots). To correct that, the page must keep its content inside the left and right safe area insets. That is a design decision for the app and it is not changed here.

## Limits of this report

- One device of each model, 10 runs for each build, one day.
- The iPhone runs iOS 27.3, which is a beta build.
- The Shiny Skia packages are a development build (commit `4eca507`, version 0.1.0-dev). The Shiny notes for that commit say that Release builds of the Android host were not tried before and that Android was tested with the Mono runtime only. The Skia Android build here uses CoreCLR.
- The first frame is measured in the app (see "Notes on the numbers"). It is not measured with a camera.
- A known issue in the handoff document ("On Android .NET 11, the flyout items look blank") did not occur in the Release build on the Pixel 8: the flyout screenshot shows the items.

## Files

| File | Content |
|---|---|
| [startup-benchmark.md](startup-benchmark.md) | Procedure, build commands, full result tables, device notes |
| [handoff-startup-benchmark.md](handoff-startup-benchmark.md) | Prerequisites for another machine |
| `scripts/startup-bench.sh` | The benchmark script |
| `src/Telepathic.Skia.iOS`, `src/Telepathic.Skia.Android` | The Skia heads |
