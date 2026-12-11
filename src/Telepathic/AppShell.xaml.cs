using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Font = Microsoft.Maui.Font;
namespace Telepathic;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		ThemeSegmentedControl.ItemsSource = (System.Collections.IEnumerable)Resources["ThemeSegments"];
		ApplyTheme();
		Application.Current!.RequestedThemeChanged += (_, _) => ApplyTheme();
	}

	void ApplyTheme()
	{
		var application = Application.Current!;
		var dark = application.RequestedTheme == AppTheme.Dark;

		// The control shows the theme in use. It does not select one: until the user selects the other segment, the
		// app follows the theme of the system (see SfSegmentedControl_SelectionChanged).
		ThemeSegmentedControl.SelectedIndex = dark ? 1 : 0;

		// A Style setter for Shell.FlyoutBackground with an app theme binding kept the color of the theme at launch
		// (.NET MAUI 11.0.10 on iOS, native and Skia). Thus the color is set here.
		if (application.Resources.TryGetValue("Surface0", out var value) && value is CommunityToolkit.Maui.AppThemeColor surface
			&& (dark ? surface.Dark : surface.Light) is { } color)
			FlyoutBackgroundColor = color;

#if DRAWN
		// Workaround for the Skia backend (Platform.Maui.Skia 0.2.0-dev): a flyout row keeps the image of its icon
		// when the Color of the FontImageSource changes, so the icons keep the color of the earlier theme. A new
		// FontImageSource makes the row load the icon again. Remove when the backend draws the icon again on a
		// change of the source. See docs/skia-backend-report.md.
		foreach (var item in Items)
			foreach (var section in item.Items)
				foreach (var content in section.Items)
					if (content.Icon is FontImageSource icon)
					{
						var copy = new FontImageSource { Glyph = icon.Glyph, FontFamily = icon.FontFamily, Size = icon.Size, Color = icon.Color };
						Utilities.ThemedIcon.SetColor(copy, Utilities.ThemedIcon.GetColor(icon));
						content.Icon = copy;
					}
#endif
	}
#if IOS && !DRAWN
	// Workaround for .NET MAUI 11.0.10 on iOS 27: the container of the flyout header gets its size, but it does not
	// lay out the header. The header keeps a 0 x 0 frame and is not shown. A layout pass of the container corrects it.
	protected override void OnPropertyChanged(string? propertyName = null)
	{
		base.OnPropertyChanged(propertyName);
		if (propertyName == nameof(FlyoutIsPresented) && FlyoutIsPresented)
		{
			LayOutFlyoutHeader();
			Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), LayOutFlyoutHeader);
		}
	}

	void LayOutFlyoutHeader()
	{
		if ((FlyoutHeader as View)?.Handler?.PlatformView is UIKit.UIView { Superview: { } container } header && header.Frame.IsEmpty)
		{
			container.SetNeedsLayout();
			container.LayoutIfNeeded();
		}
	}
#endif

#if SCREEN_TOUR
	internal void TourSelectThemeSegment(int index) => ThemeSegmentedControl.SelectedIndex = index;
#endif
	public static async Task DisplaySnackbarAsync(string message)
	{
		CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

		var snackbarOptions = new SnackbarOptions
		{
			BackgroundColor = Color.FromArgb("#FF3300"),
			TextColor = Colors.White,
			ActionButtonTextColor = Colors.Yellow,
			CornerRadius = new CornerRadius(0),
			Font = Font.SystemFontOfSize(18),
			ActionButtonFont = Font.SystemFontOfSize(14)
		};

		var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);

		await snackbar.Show(cancellationTokenSource.Token);
	}

	public static async Task DisplayToastAsync(string message)
	{
		// Toast is currently not working in MCT on Windows
		if (OperatingSystem.IsWindows())
			return;

		var toast = Toast.Make(message, textSize: 18);

		var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
		await toast.Show(cts.Token);
	}

	private void SfSegmentedControl_SelectionChanged(object sender, Syncfusion.Maui.Toolkit.SegmentedControl.SelectionChangedEventArgs e)
    {
		// A selection of the theme that is in use is not a choice by the user (ApplyTheme makes such selections).
		var selected = e.NewIndex == 0 ? AppTheme.Light : AppTheme.Dark;
		if (selected != Application.Current!.RequestedTheme)
			Application.Current.UserAppTheme = selected;
    }
}
