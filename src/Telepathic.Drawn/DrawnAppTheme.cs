namespace Telepathic.Drawn;

/// <summary>
/// The Telepathic palette (Resources/Styles/Colors.taskomatic.xaml) as tokens of the drawn backend. The backend uses
/// the tokens for the parts that the app does not style: focus rings, selections, switch and check box accents,
/// popups of pickers, dialogs. Its default tokens are a purple Material palette.
/// </summary>
public static class DrawnAppTheme
{
	public static void Apply()
	{
		BackendTheme.Light = BackendTheme.Light with
		{
			Background = BackendColor.Parse("#F5F5F5"),
			Surface = BackendColor.Parse("#FFFFFF"),
			SurfaceVariant = BackendColor.Parse("#DBDBDB"),
			OnSurface = BackendColor.Parse("#000000"),
			OnSurfaceMuted = BackendColor.Parse("#404040"),
			Outline = BackendColor.Parse("#C2C2C2"),
			Primary = BackendColor.Parse("#F04B25"),
			OnPrimary = BackendColor.Parse("#F5F5F5"),
			PrimaryContainer = BackendColor.Parse("#FBD5CB"),
			Error = BackendColor.Parse("#D32F2F"),
		};
		BackendTheme.Dark = BackendTheme.Dark with
		{
			Background = BackendColor.Parse("#121212"),
			Surface = BackendColor.Parse("#1E1E1E"),
			SurfaceVariant = BackendColor.Parse("#2B2B2B"),
			OnSurface = BackendColor.Parse("#FFFFFF"),
			OnSurfaceMuted = BackendColor.Parse("#ACACAC"),
			Outline = BackendColor.Parse("#454545"),
			Primary = BackendColor.Parse("#F04B25"),
			OnPrimary = BackendColor.Parse("#F5F5F5"),
			PrimaryContainer = BackendColor.Parse("#5C2314"),
			Error = BackendColor.Parse("#EF5350"),
		};
	}
}

/// <summary>
/// Workarounds for the Shiny drawn backends. Each one names the condition to remove it.
/// See docs/skia-backend-report.md.
/// </summary>
public static class DrawnWorkarounds
{
	public static void OnThemeChanged(Application application)
	{
#if IOS
		// The iOS host does not give the app theme to UIKit, so the system keyboard keeps the theme of the system
		// when the app selects a theme (Application.UserAppTheme). Native .NET MAUI sets the window's
		// OverrideUserInterfaceStyle. Remove when the host does that.
		var style = application.UserAppTheme switch
		{
			AppTheme.Dark => UIKit.UIUserInterfaceStyle.Dark,
			AppTheme.Light => UIKit.UIUserInterfaceStyle.Light,
			_ => UIKit.UIUserInterfaceStyle.Unspecified,
		};
		foreach (var scene in UIKit.UIApplication.SharedApplication.ConnectedScenes)
			if (scene is UIKit.UIWindowScene windowScene)
				foreach (var window in windowScene.Windows)
					if (window.OverrideUserInterfaceStyle != style)
						window.OverrideUserInterfaceStyle = style;
#endif
	}
}
