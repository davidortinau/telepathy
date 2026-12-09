#if SKIA
using Microsoft.Maui.Platform.Skia;
using SkiaSharp;

namespace Telepathic.Skia;

/// <summary>
/// The Telepathic palette (Resources/Styles/Colors.taskomatic.xaml) as tokens of the Skia backend. The backend uses
/// the tokens for the parts that the app does not style: focus rings, selections, switch and check box accents,
/// popups of pickers, dialogs. Its default tokens are a purple Material palette.
/// </summary>
public static class SkiaAppTheme
{
	public static void Apply()
	{
		SkiaTheme.Light = SkiaTheme.Light with
		{
			Background = SKColor.Parse("#F5F5F5"),
			Surface = SKColor.Parse("#FFFFFF"),
			SurfaceVariant = SKColor.Parse("#DBDBDB"),
			OnSurface = SKColor.Parse("#000000"),
			OnSurfaceMuted = SKColor.Parse("#404040"),
			Outline = SKColor.Parse("#C2C2C2"),
			Primary = SKColor.Parse("#F04B25"),
			OnPrimary = SKColor.Parse("#F5F5F5"),
			PrimaryContainer = SKColor.Parse("#FBD5CB"),
			Error = SKColor.Parse("#D32F2F"),
		};
		SkiaTheme.Dark = SkiaTheme.Dark with
		{
			Background = SKColor.Parse("#121212"),
			Surface = SKColor.Parse("#1E1E1E"),
			SurfaceVariant = SKColor.Parse("#2B2B2B"),
			OnSurface = SKColor.Parse("#FFFFFF"),
			OnSurfaceMuted = SKColor.Parse("#ACACAC"),
			Outline = SKColor.Parse("#454545"),
			Primary = SKColor.Parse("#F04B25"),
			OnPrimary = SKColor.Parse("#F5F5F5"),
			PrimaryContainer = SKColor.Parse("#5C2314"),
			Error = SKColor.Parse("#EF5350"),
		};
	}
}

/// <summary>
/// Workarounds for the Shiny Skia backend (Platform.Maui.Skia 0.2.0-dev). Each one names the condition to remove it.
/// See docs/skia-backend-report.md.
/// </summary>
public static class SkiaWorkarounds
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
#endif
