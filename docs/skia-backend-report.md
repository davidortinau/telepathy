# Shiny MAUI Skia backend on iOS: findings from the Telepathic screen review

Date: 2026-12-09. For the maintainer of [shinyorg/mauiplatforms](https://github.com/shinyorg/mauiplatforms) (Skia backend).

This report lists the items that the library must investigate, correct, or decide. The source is a review of all screens of Telepathic on an iPhone, with the native .NET MAUI build and the Skia build side by side. Items that are caused by the app are not in the list. They are named at the end so that you do not look for them.

| | |
|---|---|
| Library | `Platform.Maui.Skia`, `.iOS`, `.SkiaSharp` 0.2.0-dev, built from commit `ac77a6f` (tag `skia-v0.2.0-beta`) |
| App | Telepathic, branch `davidortinau-net11-skia-migration`, .NET MAUI 11.0.10, heads `src/Telepathic` (native) and `src/Telepathic.Skia.iOS` |
| Devices | iPhone (iPhone19,4), iOS 27.3. iPhone Duo simulator, iOS 27.2. The results are the same on the two. |
| State of the app | The findings are from the app before its fixes. The workarounds in the summary are in commit `6b20199` and later, and they were checked on the iPhone. |
| Important property of this iPhone | In portrait, the status items are in a rail on the right edge. The safe area has a right inset of 84 pt (window 466 × 678 pt). |

In all pictures with two screens, the native build is on the left and the Skia build is on the right.

> **After this report (2026-12-11):** the Skia heads use `Platform.Maui.Skia` 0.2.3, which has corrections for items of this report, and the app has heads for the Impeller and Microsoft.Maui.Graphics backends. The file paths in this report are those of commit `3ebd386`. The files of the Skia heads are now in `src/Telepathic.Drawn` (`SyncfusionDrawnHandlers.cs`, `DrawnAppTheme.cs` with `DrawnWorkarounds`). See [drawn-backends-benchmark-report.md](drawn-backends-benchmark-report.md).

## Summary

| # | Item | Type | Workaround in Telepathic |
|---|---|---|---|
| 1 | A flyout row keeps the old icon when the `Color` of its `FontImageSource` changes | Correct | Yes: `AppShell.xaml.cs` gives each `ShellContent` a new `FontImageSource` on a theme change |
| 2 | The system keyboard does not follow `Application.UserAppTheme` | Correct | Yes: `SkiaWorkarounds.OnThemeChanged` sets `OverrideUserInterfaceStyle` on the windows |
| 3 | A vertical `ScrollView` with default `SafeAreaEdges` is inset by a side band. Native does not inset it. | Investigate, then decide | No. The app now keeps its content out of the side band on all pages. |
| 4 | A layout in a `ScrollView` is not padded for a side band. Native pads it. | Investigate, then decide | No. Same as 3. |
| 5 | Control libraries with a portable build that has stubs (Syncfusion.Maui.Toolkit): no text, no touch, no redraw | Decide | Yes: handlers in the app, and a build step that changes the stubs of the portable assembly |
| 6 | Look of the drawn controls on iOS (check box, switch, text field, picker, toolbar item). The picker field has no switch for its frame. | Decide | In part: the frame of a text box in an outlined container is off (`ShowFrame`) |
| 7 | Default tokens are a purple Material palette. An app does not know that it must set `SkiaTheme`. | Decide (documentation) | Yes: `SkiaAppTheme.Apply()` sets the tokens from the app palette |
| 8 | Differences on Android that are still open from the startup report | Investigate | No |

## 1. A flyout row keeps the old icon when the `Color` of its `FontImageSource` changes

**Type: correct.**

![Flyout after a change from light to dark](images/skia-backend-report/flyout-icons-after-theme-change.png)

The app was started in the light theme, the flyout was opened, and the theme control in the flyout footer changed the theme to dark. In the native build the icons become white. In the Skia build they stay black (only the icon of the selected row can be seen, on its lighter background).

- The icons are `FontImageSource` resources, set as `ShellContent.Icon`.
- On a theme change, the app sets `FontImageSource.Color` (see `src/Telepathic/Utilities/ThemedIcon.cs`). The property change occurs: the two icons of the theme control in the same picture use the same mechanism, and they change.
- The app has a `Style` with `Class="FlyoutItemLabelStyle"`, so the rows are the Grid / Image / Label views of your default template (readme, "Shell flyout items"). The label gets the new color. The image does not.
- The rows without a template probably have the same problem: `LoadFlyoutIconAsync` in `ShellHandler.cs` loads the image one time, and the handler reacts to a change of the `Icon` property, not to a change in the source object.

Expected: the row draws the icon again when the `ImageSource` raises its change event (`FontImageSource` properties `Color`, `Glyph`, `Size`, `FontFamily`).

Workaround in the app: a new `FontImageSource` object for each `ShellContent.Icon` on a theme change (`AppShell.ApplyTheme`, `#if SKIA`). With it, the icons have the correct color on the iPhone and on a Pixel 8.

## 2. The system keyboard does not follow `Application.UserAppTheme`

**Type: correct.**

<img src="images/skia-backend-report/keyboard-light-in-dark-theme.png" width="300" alt="Light keyboard in the dark app theme">

The system is in light mode and the app selected the dark theme (`UserAppTheme = Dark`). The keyboard is the light keyboard.

- The iOS host has no code for this: there is no `OverrideUserInterfaceStyle` and no `keyboardAppearance` in `src/Platform.Maui.Skia.iOS`.
- Native .NET MAUI sets `OverrideUserInterfaceStyle` on the window when `UserAppTheme` is set, so UIKit parts (keyboard, system menus) use the app theme.
- The native build was not examined for this picture, because the test tools cannot put the focus in a native text field on a device.

Expected: the host sets `OverrideUserInterfaceStyle` on its window (or `keyboardAppearance` on its text input object) from `SkiaTheme.UserTheme`. If you set the window style, `IosSkiaPlatform` then reads the overridden style as the system theme. That has no effect while `UserTheme` is set, but examine the change back to `Unspecified`.

Workaround in the app: `SkiaWorkarounds.OnThemeChanged` in `src/Telepathic/Skia/SkiaAppTheme.cs` sets the style on all windows. With it, the keyboard is dark in the dark app theme on the iPhone.

## 3. A vertical `ScrollView` with default `SafeAreaEdges` is inset by a side band

**Type: investigate, then decide.**

![Projects page](images/skia-backend-report/safe-area-scrollview-projects.png)

```xml
<ContentPage SafeAreaEdges="None">
    <Grid SafeAreaEdges="None">
        <ScrollView>                      <!-- SafeAreaEdges not set -->
            <VerticalStackLayout Margin="...">
```

- Native: the content of the `ScrollView` uses the full width and goes below the rail.
- Skia: the content is 84 pt narrower. It stops at the rail.

The same occurs when nothing sets `SafeAreaEdges` (`ContentPage` > `ScrollView` > `VerticalStackLayout`):

![Categories and Tags page](images/skia-backend-report/safe-area-scrollview-manage.png)

Our reading of the cause: `SkiaScrollView.ContentInset` gets all four bands. On iOS, MAUI's `ScrollView` with `Default` leaves the insets to UIKit (`contentInsetAdjustmentBehavior` automatic), and UIKit adjusts only the axis that scrolls. A vertical scroll view thus gets the top and bottom insets, not the left and right insets.

Your notes for `ac77a6f` say that landscape side rails were not checked on a device. This iPhone has a side band in portrait, so it shows the case.

Decision: the Skia result is the better one for the user (no content below the rail). It is not the native result. If parity is the goal, apply only the insets of the scroll axis for `Default`.

## 4. A layout in a `ScrollView` is not padded for a side band

**Type: investigate, then decide.**

![Task rows on the main page](images/skia-backend-report/safe-area-rows-in-scrollview.png)

```xml
<ContentPage SafeAreaEdges="None">
    <Grid SafeAreaEdges="None">
        <ScrollView SafeAreaEdges="None">
            <VerticalStackLayout>
                ...
                <Border>                                   <!-- the row -->
                    ...
                    <Grid ColumnDefinitions="Auto,*,Auto,Auto" Padding="15">
                        <CheckBox />
                        <Label Grid.Column="1" LineBreakMode="TailTruncation" />
```

- Native: the row goes to the right edge of the page, but the text ends approximately 84 pt before the end of the row ("Gather research sources from pee…"). A layout in the row is padded by the right band, although it is in a `ScrollView` with `SafeAreaEdges="None"`.
- Skia: the text goes to the padding of the row, below the rail. This agrees with your rule "nothing inside a scroll view pads".

We do not know which element the native build pads. The chart card at the top of the same page shows the same effect: native hides the legend labels, Skia shows them.

Decision: do not copy the native behavior without a check. In the native build, this behavior caused a layout that did not end on this iPhone (a `ScrollView` in a Syncfusion legend became narrower by the inset, then was outside the band, then became wide again). See "The iOS launch problem and its fix" in [startup-benchmark-report.md](startup-benchmark-report.md). The Skia rule is simpler and has no such loop.

## 5. Control libraries with a portable build that has stubs

**Type: decide.** The example is `Syncfusion.Maui.Toolkit` 1.0.12, as a `SkiaPortablePackage`.

![New task page](images/skia-backend-report/syncfusion-new-task.png)

![Profile page](images/skia-backend-report/syncfusion-profile.png)

`SkiaPortablePackage` uses the `lib/net10.0` assembly of the package. In that assembly, the platform parts are stubs:

| Part | In the portable assembly | Result in the Skia build |
|---|---|---|
| Handlers (`SfViewHandler`, `SfDrawableViewHandler`) | Throw | The app must supply handlers. Telepathic has two, for `IDrawableLayout` and `IDrawableView` (`src/Telepathic.Skia.iOS/SyncfusionSkiaHandlers.cs`). |
| `TextMeasurer.CreateTextMeasurer()` | `throw new NotImplementedException()` | `SfTextInputLayout.OnDraw` stops at its first step. No outline and no hint. An empty field cannot be seen. The exception occurs on each frame (approximately 400 in a few seconds on one page). |
| `CanvasExtensions.DrawText(ICanvas, ...)` (two overloads) | `throw new NotImplementedException()` | No text from any Syncfusion control. `SegmentItemView.Draw` stops. |
| `TouchDetector.SubscribeNativeTouchEvents` | Empty | No touch. The theme control in the flyout footer (`SfSegmentedControl`) does not react. |
| Redraw (`InvalidateDrawable`) | Goes to the handler types above | No redraw after a change. The app's handlers redraw for 1.5 s after a change as a replacement. |

This is not a defect of the backend. It is a limit of `SkiaPortablePackage` that an app author finds late: the app builds, starts, and shows most of the control.

Decisions for the library:

- Document the limit: a portable assembly can have stubs, and the page of the package must say how to find them (the exceptions go to `SkiaDiagnostics` or the console).
- Decide if adapters for common control libraries are in scope (a `Platform.Maui.Skia.Syncfusion` package, or a sample).
- A hook that lets a handler ask for a redraw on the next frame without a timer would remove the 1.5 s window in the app's handlers.

What the app had to learn about input to make touch work, which the documentation can say:

- A plain container node is not a target of the hit test. A handler for a control that draws itself must set `SkiaView.HandlesInput`. Without it, a press on the theme control went to a `ScrollView` behind the segments.
- Only the node that handles the press gets the release. A handler must set `Handled` on `PointerPressed` to get `PointerReleased`.
- After that, the nodes above do not get the press. Syncfusion has controls in controls (`SfEffectsView` in `SegmentItemView` in `SfSegmentedControl`), and on the platforms each one has its own recognizers that all see the touch. The app's handler gives the events to the Syncfusion controls above it by itself.
- `YieldsDragToAncestors` must be set, or a list cannot be scrolled with a drag that starts on such a control.
- A node that is removed and added again loses the focus and its pointer capture. The app's handler first made its list of child nodes again when Syncfusion changed the children of an `SfTextInputLayout`, and a text field in it lost the focus less than 300 ms after a touch. A handler must keep the nodes that stay.

Workaround in the app: see "Syncfusion in the Skia heads" in [startup-benchmark.md](startup-benchmark.md). With it, `SfTextInputLayout` draws its outline and hint, and the theme control and `SfExpander` react to touch.

## 6. Look of the drawn controls on iOS

**Type: decide.** These are not defects. They are the places where the Skia build looks least like an iOS app.

![Task page](images/skia-backend-report/controls-task-detail.png)

![Picker, opened](images/skia-backend-report/controls-picker.png)

| Control | Native iOS | Skia 0.2.0 |
|---|---|---|
| `CheckBox` | Circle | Square with round corners |
| `Switch` | `UISwitch` | Material switch with an outline |
| `Entry`, `Picker` without a style | No border | Outlined box, focus ring in the `Primary` token |
| `Entry` or `Picker` in a container that has an outline (`SfTextInputLayout`) | One outline | Two outlines. `SkiaTextBoxView.ShowFrame = false` removes the frame of the text box. `SkiaPickerFieldView` has no such property, and no MAUI property removes the frame. |
| `Switch` in a slot that is wider than the switch | At the start of the slot | In the center of the slot |
| `Picker`, opened | Wheel or menu of the system | Drawn list below the field, with a check mark |
| `ToolbarItem` with text | Glass button | Text |
| Back and flyout buttons | iOS 27 puts them as round buttons below the rail on this iPhone | In the drawn navigation bar, at the top left |

The picture of the task page also shows item 5 (no outline and no hint in the Skia build, before the workaround).

Decision: say in the documentation that the drawn controls have one look on all platforms, or add an iOS style for the controls in the table, as you did for the flyout rows in 0.2.0.

## 7. The default tokens are a purple Material palette

**Type: decide (documentation).**

An app that styles its pages with its own colors still gets purple in the parts that it does not style: the focus ring of a text field, the selected row of a picker, the switch. The picker picture in item 6 shows this.

`SkiaTheme.Light` and `SkiaTheme.Dark` can be replaced, and that corrects it. The readme does not tell an app author to do this, and the token names do not agree with the names that MAUI templates use (`Primary`, `Secondary`, `Gray100`...).

Suggestion: a short section "Give the backend your colors" in the readme, with an example of `SkiaTheme.Light = SkiaTheme.Light with { Primary = ..., PrimaryContainer = ... }` before `MauiApp.CreateBuilder()`.

Workaround in the app: `SkiaAppTheme.Apply()` in `src/Telepathic/Skia/SkiaAppTheme.cs`.

## 8. Differences on Android that are still open

From [startup-benchmark-report.md](startup-benchmark-report.md), Skia 0.2.0 on a Pixel 8 (Android 17) and a Galaxy S24 (Android 15):

- The time from the `MainPage` constructor to the first frame is 431 ms to 470 ms. On the iPhone it is 104 ms.
- On the Pixel 8 (gesture navigation), the round add button is ~23 dp higher than in the native build. On the Galaxy S24 (three buttons) it is at the same position.
- The first project card has three lines of text. Native has four lines.
- The drawn title bar has a thin line below it, and the title is nearer to the menu button than in the native build.
- The strip behind the status bar is `colorPrimaryDark`. In the native build it has the lighter `colorPrimary` color.
- With the flyout open, the status bar keeps its color. In the native build, the flyout goes below the status bar.

## Examined, and not in the library

These were seen in the same review. They are in the app or in .NET MAUI, and they occur in the native build too:

- **The flyout was white with white text (or dark with dark text).** A `Style` setter for `Shell.FlyoutBackground` with an app theme binding kept the color of the theme at launch. The app now sets `FlyoutBackgroundColor` in code.
- **The app always started in the dark theme.** The app selected a segment of its theme control at startup, and that set `UserAppTheme`.
- **Icons kept the color of an earlier theme.** A `FontImageSource` in a `ResourceDictionary` is not in the element tree, so its app theme binding does not get all changes. The app now sets the color directly.
- **Tag labels had dark text on a dark tag.** The app used a page color for the text.
- **The flyout header image is not shown in the native iOS build.** The Skia build shows it.

What works in the Skia build with touch: the menu button, the flyout rows, the project cards, the add button, the picker, and the focus and keyboard of a text field.

## How to reproduce

The app has a hook that puts it in a known state at launch, because the test tools cannot tap on a device. It is only in builds with `-p:ScreenTour=true`.

```bash
dotnet build src/Telepathic.Skia.iOS -c Release -f net11.0-ios -r iossimulator-arm64 -p:ScreenTour=true
xcrun simctl install booted src/Telepathic.Skia.iOS/bin/Release/net11.0-ios/iossimulator-arm64/Telepathic.Skia.iOS.app
SIMCTL_CHILD_TP_STEPS="theme:dark;go://projects" xcrun simctl launch --console booted com.simplyprofound.telepathic.skia
```

`TP_STEPS` is a list of steps, separated by `;`. One step runs each 1.2 s.

| Step | Effect |
|---|---|
| `theme:light`, `theme:dark` | Sets `Application.UserAppTheme` |
| `toggle:0`, `toggle:1` | Selects a segment of the theme control in the flyout footer |
| `go://projects`, `go:task?id=1` | Shell navigation |
| `flyout:1`, `flyout:0` | Opens or closes the flyout |
| `scroll:700` | Scrolls the first `ScrollView` of the page |
| `tap:120,300` | A touch at that point, in points (Skia builds only: it calls `SkiaRoot.OnPointerPressed` and `OnPointerReleased`) |

On a device, give the variable with `xcrun devicectl device process launch --environment-variables '{"TP_STEPS":"..."}'`. The source is `src/Telepathic/Diagnostics/ScreenTour.cs`.

Routes: `//main`, `//projects`, `//manage`, `//profile`, `//memory-debug`, `project?id=1`, `task?id=1`, `task`, `mydata`.
