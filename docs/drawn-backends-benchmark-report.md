# Telepathic startup with three drawn backends: Skia, Impeller, and Microsoft.Maui.Graphics

Date: 2026-12-11. Branch: `davidortinau-net11-skia-migration`.

This report compares the cold-start time and the look of five builds of Telepathic on three phones. Three of the builds draw the app with a [Shiny MAUI drawn backend](https://shinylib.net/mauiplatforms/): Skia, Impeller, and Microsoft.Maui.Graphics. The other two are the native .NET MAUI builds on .NET 11 and .NET 10. The procedure and the build steps are in [startup-benchmark.md](startup-benchmark.md). The earlier report, with Skia 0.1.0 and 0.2.0 only, is [startup-benchmark-report.md](startup-benchmark-report.md).

## Summary

- **All three drawn backends give the first frame sooner than native .NET 11 on the iPhone and the Pixel 8.** On the iPhone they need less than half of the native time.
- **Skia and Maui.Graphics are the fastest, and they are close to each other.** Skia is first on the iPhone (232 ms) and the Pixel 8 (832 ms). Maui.Graphics is first on the Galaxy S24 (612 ms).
- **Impeller is the slowest of the three on each phone.** The difference is small on the iPhone (250 ms). On the Galaxy S24, Impeller (722 ms) is at the level of the native build (736 ms). The extra time is before the first page is made, where the backend makes its GPU context.
- **The three drawn builds look almost the same as each other and as native.** Impeller and Maui.Graphics do not have some corrections that Skia 0.2.3 has: the iOS look of the check box and the switch, and details of the Android title bar. Each of the two also draws some bold text too light (Maui.Graphics on iOS, Impeller on Android).
- **Maui.Graphics gives the smallest app.** The Android package is 42.6 MB, against 50.3 MB for native.
- **No Android build meets the 600 ms target.** Maui.Graphics on the Galaxy S24 is the nearest (612 ms).
- **One app control cannot be shown by Impeller and Maui.Graphics.** These two backends have no SkiaSharp. The animated "thinking" header is a SkiaSharp view, and those two heads show a plain label in its place.

## What was measured

Each number is the median of 10 cold starts, in milliseconds from the OS process start to the first frame. All builds are Release builds with the startup trace (`-p:StartupTrace=true`). All numbers are from 2026-12-11. Each build had three sets of 10 starts on each phone. The first set after the install is not in the tables.

| Build | What it is |
|---|---|
| .NET 11 Skia 0.2.3 | `src/Telepathic.Skia.iOS`, `src/Telepathic.Skia.Android`: drawn by SkiaSharp |
| .NET 11 Maui.Graphics 0.1.1 | `src/Telepathic.Graphics.iOS`, `src/Telepathic.Graphics.Android`: drawn through `Microsoft.Maui.Graphics.ICanvas` on the 2D API of the platform (CoreGraphics on iOS, a hardware canvas on Android) |
| .NET 11 Impeller 0.2.1 | `src/Telepathic.Impeller.iOS`, `src/Telepathic.Impeller.Android`: drawn by Flutter's Impeller renderer (Metal on iOS, OpenGL ES 3 on Android) |
| .NET 11 native | `src/Telepathic`: .NET MAUI 11 with native controls |
| .NET 10 native | The baseline commit (`fcbee09`): .NET MAUI 10 with native controls. The builds are those of 2026-12-08, without the later changes of the app. |

The three drawn builds have the same app sources and the same XAML as the native build. The backend packages are built from source at the commit of the tags `skia-v0.2.3-beta`, `mg-v0.1.1-beta` and `impeller-v0.2.1-beta` (`7dac3e8`), with the native Impeller library that the packages are pinned to.

| Phone | OS |
|---|---|
| iPhone (iPhone19,4) | iOS 27.3 |
| Samsung Galaxy S24 (SM-S921U1) | Android 15 |
| Google Pixel 8 | Android 17 |

## Results

First frame, median ms (minimum–maximum). The fastest build on each phone is bold.

| Build | iPhone | Galaxy S24 | Pixel 8 |
|---|---|---|---|
| .NET 11 Skia 0.2.3 | **232** (229–237) | 634 (629–671) | **832** (821–842) |
| .NET 11 Maui.Graphics 0.1.1 | 240 (234–257) | **612** (606–631) | 872 (853–900) |
| .NET 11 Impeller 0.2.1 | 250 (243–253) | 722 (715–732) | 906 (900–926) |
| .NET 11 native | 520 (518–523) | 736 (729–743) | 1,174 (1,129–1,197) |
| .NET 10 native | 575 (570–584) | 1,006 (993–1,028) | 1,392 (1,337–1,399) |

The drawn builds against .NET 11 native (first frame):

| Build | iPhone | Galaxy S24 | Pixel 8 |
|---|---|---|---|
| .NET 11 Skia 0.2.3 | 55% less | 14% less | 29% less |
| .NET 11 Maui.Graphics 0.1.1 | 54% less | 17% less | 26% less |
| .NET 11 Impeller 0.2.1 | 52% less | 2% less | 23% less |
| .NET 10 native | 11% more | 37% more | 19% more |

Where the time goes, median ms:

| Phone | Build | First managed code | MauiApp built | MainPage constructor | First frame | Builder (first code to MauiApp built) | Constructor to first frame |
|---|---|---|---|---|---|---|---|
| iPhone | .NET 11 Skia 0.2.3 | 45 | 96 | 130 | 232 | 51 | 102 |
| iPhone | .NET 11 Maui.Graphics 0.1.1 | 43 | 92 | 122 | 240 | 49 | 118 |
| iPhone | .NET 11 Impeller 0.2.1 | 44 | 101 | 130 | 250 | 57 | 120 |
| iPhone | .NET 11 native | 45 | 80 | 136 | 520 | 35 | 384 |
| iPhone | .NET 10 native | 81 | 107 | 166 | 575 | 26 | 409 |
| Galaxy S24 | .NET 11 Skia 0.2.3 | 114 | 175 | 250 | 634 | 61 | 384 |
| Galaxy S24 | .NET 11 Maui.Graphics 0.1.1 | 112 | 182 | 260 | 612 | 70 | 352 |
| Galaxy S24 | .NET 11 Impeller 0.2.1 | 114 | 278 | 351 | 722 | 164 | 371 |
| Galaxy S24 | .NET 11 native | 102 | 132 | 296 | 736 | 30 | 440 |
| Galaxy S24 | .NET 10 native | 84 | 132 | 294 | 1,006 | 48 | 712 |
| Pixel 8 | .NET 11 Skia 0.2.3 | 140 | 237 | 344 | 832 | 97 | 488 |
| Pixel 8 | .NET 11 Maui.Graphics 0.1.1 | 134 | 273 | 383 | 872 | 139 | 489 |
| Pixel 8 | .NET 11 Impeller 0.2.1 | 136 | 319 | 419 | 906 | 183 | 487 |
| Pixel 8 | .NET 11 native | 116 | 158 | 410 | 1,174 | 42 | 764 |
| Pixel 8 | .NET 10 native | 94 | 161 | 398 | 1,392 | 67 | 994 |

What the numbers show:

- **The drawn backends gain their time after the page constructor**, in the first measure, layout, and draw of the page. On the iPhone this part is 102 ms to 120 ms for the three drawn builds and 384 ms for native. On the Pixel 8 it is ~488 ms for all three, and 764 ms for native.
- **In that part, the three backends are close to each other.** The difference between them comes earlier.
- **The drawn backends lose time in the app builder** (from the first managed code to the built `MauiApp`): the backend makes its handlers, fonts, and drawing context there. Native needs 35 ms (iPhone), 30 ms (Galaxy S24) and 42 ms (Pixel 8) for this part.
  - Skia: 51 ms, 61 ms, 97 ms.
  - Maui.Graphics: 49 ms, 70 ms, 139 ms.
  - Impeller: 57 ms, 164 ms, 183 ms. This is the cause of the Impeller result on Android.
- **Skia 0.2.3 gives the same number as Skia 0.2.0 on the iPhone** (232 ms on 2026-12-09).
- **.NET 11 native is faster than .NET 10 native on all three phones**, as before.

Notes on the numbers:

- The numbers of this report and of the earlier report are from different days, and the app changed between them (theme at launch, safe area, flyout). Compare builds only inside one report.
- .NET 10 on Android is the Mono runtime with profiled AOT. The .NET 11 Android builds use CoreCLR with ReadyToRun.
- For the drawn builds, the first-frame mark is the first sized layout of the page plus one dispatcher turn, as for native. On Android the OS value (`am start -W` TotalTime) agrees with the mark to 10 ms for Maui.Graphics and Impeller on the Galaxy S24, and it is ~30 ms later than the mark for all three drawn builds on the Pixel 8. For Skia on the Galaxy S24 it is ~40 ms earlier.
- The Impeller and Maui.Graphics heads do not make the SkiaSharp view of the "thinking" indicator (they make a label). The indicator is not visible at launch.

### The Galaxy S24 was measured two times

In the first pass on the Galaxy S24, the state of the screen was not controlled. The screen of this phone goes off after 30 s, and the phone was asleep when the pass ended. A phone that is asleep still starts the app and gives numbers. The sets in the tables above are from a second pass, in which the screen was on: its state was examined before and after each set.

| Build | First pass: first frame | First pass: builder | Screen on: first frame | Screen on: builder |
|---|---|---|---|---|
| .NET 11 Skia 0.2.3 | 636 | 61 | 634 | 61 |
| .NET 11 Maui.Graphics 0.1.1 | 618 | 72 | 612 | 70 |
| .NET 11 Impeller 0.2.1 | 1,114 | 538 | 722 | 164 |
| .NET 11 native | 736 | 30 | 736 | 30 |
| .NET 10 native | 1,010 | 47 | 1,006 | 48 |

Only Impeller changes: in the first pass, its builder part needed ~370 ms more. One start of the Impeller build between the two passes, with the screen on, gave 727 ms, so the screen is the probable cause. The Pixel 8 stays awake when it is on USB, and the iPhone cannot start an app when it is locked, so those two phones do not have this problem. The Android numbers of the earlier report are for Skia and native only, which do not change.

## Size

Release builds for the devices, as built for this report.

| Build | iPhone app bundle | Android package |
|---|---|---|
| .NET 11 Skia 0.2.3 | 87 MB | 51.8 MB |
| .NET 11 Maui.Graphics 0.1.1 | 81 MB | 42.6 MB |
| .NET 11 Impeller 0.2.1 | 86 MB | 48.3 MB |
| .NET 11 native | 88 MB | 50.3 MB |

The iPhone bundles are not thinned and they are not App Store builds. `impeller.framework` is 6 MB in the Impeller bundle.

## What the builds look like

In each picture, the order from left to right is: .NET 11 native, Skia 0.2.3, Impeller 0.2.1, Maui.Graphics 0.1.1.

### iPhone: main page

![Main page on the iPhone: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/iphone-main.png)

This iPhone shows its status items in a rail on the right edge. The app keeps its content to the left of the rail in all four builds.

- The cards, the chart, the text, the tags, and the add button are in the same positions in all four builds. The line breaks in the cards are the same.
- The drawn builds have their own title bar with the flyout button at the top left. Native has a round flyout button below the rail.
- Maui.Graphics draws the section titles ("Projects", "Tasks") in regular weight. The other three builds draw them semibold. The style of these titles names the system font `.SFUI-SemiBold`.

### iPhone: flyout in the dark theme

![Flyout on the iPhone in the dark theme: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/iphone-flyout-dark.png)

- The three drawn builds show the selected item as a grey row. Native shows no selection on this iPhone.
- The weight of the item text is a little different in each build. Skia is the heaviest and Maui.Graphics is the lightest.

### iPhone: Syncfusion text input layouts (Profile page)

![Profile page on the iPhone: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/iphone-profile.png)

The outlines and the floating labels are Syncfusion `SfTextInputLayout` controls. The drawn heads supply the drawing, the text, and the touch for them (see "How the heads are built").

- Skia 0.2.3 puts the switch at the left, as native does, and gives it the iOS shape. The track of a switch that is off is almost not visible on the light page.
- Impeller and Maui.Graphics draw the Material switch in the middle of the row.

### iPhone: task page in the dark theme

![Task page on the iPhone in the dark theme: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/iphone-task-dark.png)

- Skia 0.2.3 draws the check box round, as iOS does. Impeller and Maui.Graphics draw the square Material check box.

### Pixel 8: main page

![Main page on the Pixel 8: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/pixel8-main.png)

- Skia 0.2.3 has the title weight, the status bar color, and the line breaks of native.
- Impeller and Maui.Graphics have the title nearer to the flyout button, a thin line below the title bar, and a darker status bar. The first card has three lines of text, and native has four.
- Impeller draws bold text lighter than the other three builds: the title, the section titles, and the card titles.

### Pixel 8: flyout

![Flyout on the Pixel 8: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/pixel8-flyout.png)

- The drawn builds keep the orange status bar above the flyout. Native makes it dark.
- Impeller draws the item text in regular weight. Native, Skia, and Maui.Graphics draw it heavier.

### Galaxy S24: main page

![Main page on the Galaxy S24: native, Skia, Impeller, Maui.Graphics](images/drawn-backends-report/s24-main.png)

### What was examined

- On the iPhone and the iPhone Duo simulator: the main page, the flyout in the light and the dark theme, the Profile page, and the task page, for all four builds.
- In the simulator, for the three drawn builds: a touch on the theme control in the flyout changes the theme. That control is a Syncfusion control, so this shows that the touch path works in all three.
- On the Android phones: the main page of all four builds, and the flyout on the Pixel 8 (opened with a touch on the flyout button).
- Not examined in the Impeller and Maui.Graphics builds: text entry with the keyboard, the other pages, the Voice, Photo, and Sensors pages, and accessibility.

## How the heads are built

- The six drawn heads have one small project file each. The common part is in `src/Telepathic.Drawn` (see "The drawn heads" in [startup-benchmark.md](startup-benchmark.md)).
- The three backends have the same scene tree with different type names (`SkiaView`, `ImpellerView`, `MgView`, ...). `Backend.cs` gives them common names, so the app sources and the Syncfusion handlers are the same for all three.
- Syncfusion.Maui.Toolkit: the backends use the portable build of the library, which has no handlers, no text, and no touch. The heads supply them (`SyncfusionDrawnHandlers.cs`). For Impeller and Maui.Graphics, text is measured and drawn with the text layout of the backend, and no SkiaSharp is used.
- The app palette is given to each backend as theme tokens (`DrawnAppTheme.cs`).

## Notes for the maintainer of the Shiny backends

These are from this work only. They are not a full review as [skia-backend-report.md](skia-backend-report.md) was for Skia 0.2.0.

| # | Backend | Item |
|---|---|---|
| 1 | Impeller, Android | The app builder part of startup is longer than for the other two backends: 164 ms against 70 ms (Maui.Graphics) on the Galaxy S24, and 183 ms against 139 ms on the Pixel 8. In the pass in which the screen of the Galaxy S24 was probably off, it was 538 ms. The probable cause is the EGL and Impeller context that the host makes there. This was not examined with a profiler. |
| 2 | Maui.Graphics, iOS | A label with `FontFamily=".SFUI-SemiBold"` (the section titles) is drawn in regular weight. Native, Skia, and Impeller draw it semibold. The flyout items are also a little lighter than in the other builds. |
| 3 | Impeller, Android | Bold text is lighter than in native, Skia, and Maui.Graphics: the title in the title bar, the flyout items (regular weight), labels with `FontAttributes="Bold"` (section titles, card titles). |
| 4 | Impeller and Maui.Graphics | Corrections of Skia 0.2.1 to 0.2.3 that these two do not have: the iOS look of `CheckBox` and `Switch`; on Android, the position of the title, the line below the title bar, the color of the status bar strip, and the line breaks of the first card. |
| 5 | Skia 0.2.3, iOS | The track of a `Switch` that is off is almost not visible in the light theme (Profile page). The app sets the theme tokens from its palette (`DrawnAppTheme.cs`), so the cause can be a token that the app must set. This was not examined. |
| 6 | Impeller | The default list of portable packages in `Platform.Maui.Impeller.iOS.props` has names that do not exist (`Microsoft.Maui.Graphics.Impeller`, `ImpellerSharp.Views.Maui.Core`, `ImpellerSharp.Views.Maui.Controls`). They look like the Skia names after a rename. They do no harm. |
| 7 | Documentation | The Impeller and Maui.Graphics pages on shinylib.net say that the packages are not on NuGet. On 2026-12-11, nuget.org has `Platform.Maui.Impeller.*` 0.2.1-beta and `Platform.Maui.Graphics.*` 0.1.1-beta. |
| 8 | All three | A handler for a third-party control must be written one time for each backend, or with aliases as here, because the type names differ. The plan in `docs/plans/third-party-libraries.md` (a common `Platform.Maui.Drawn` contract) removes this need. The Syncfusion handlers of this app are an example of what such a contract must hold: a drawable view, a drawable layout, text measure and draw, and pointer events. |

What worked without changes: the portable-package swap (`ImpellerPortablePackage`, `MgPortablePackage`), CommunityToolkit.Maui, Shell with the flyout, the theme change, SVG and font images, and the device build with the Impeller framework on a physical iPhone.

## Limits of this report

- One device of each model, and 10 runs for each set.
- The iPhone runs iOS 27.3, which is a beta build.
- The backend packages are development builds from source (`0.2.3-dev`, `0.1.1-dev`, `0.2.1-dev`) at the commit of the release tags. They are not the packages from nuget.org.
- The first frame is measured in the app. It is not measured with a camera.
- The .NET 10 builds are those of 2026-12-08. They do not have the later changes of the app.
- The workarounds for Skia 0.2.0 in the app (keyboard theme, flyout icons) are still in the app for all three backends. This work did not examine which of them Skia 0.2.3 makes unnecessary.

## Files

| File | Content |
|---|---|
| [startup-benchmark.md](startup-benchmark.md) | Procedure, build steps, the drawn heads, rules for stable numbers |
| [handoff-startup-benchmark.md](handoff-startup-benchmark.md) | How to build the backend packages from source |
| [startup-benchmark-report.md](startup-benchmark-report.md) | The earlier report: .NET 10, .NET 11, Skia 0.1.0 and 0.2.0 |
| [skia-backend-report.md](skia-backend-report.md) | Findings for the Skia backend 0.2.0 |
| `bench-results/` (not in git) | One CSV file for each set |
