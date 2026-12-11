// The three Shiny drawn backends (Skia, Impeller, Microsoft.Maui.Graphics) have the same scene tree with different type
// names. These names let the app sources and the handlers in this folder be the same for all three.
#if SKIA
global using BackendView = Microsoft.Maui.Platform.Skia.SkiaView;
global using BackendLayoutView = Microsoft.Maui.Platform.Skia.Handlers.SkiaLayoutView;
global using BackendRoot = Microsoft.Maui.Platform.Skia.SkiaRoot;
global using BackendPointerEventArgs = Microsoft.Maui.Platform.Skia.SkiaPointerEventArgs;
global using BackendPointerDevice = Microsoft.Maui.Platform.Skia.SkiaPointerDevice;
global using BackendPointerButtons = Microsoft.Maui.Platform.Skia.SkiaPointerButtons;
global using BackendKeyModifiers = Microsoft.Maui.Platform.Skia.SkiaKeyModifiers;
global using BackendTheme = Microsoft.Maui.Platform.Skia.SkiaTheme;
global using BackendColor = SkiaSharp.SKColor;
global using BackendCanvas = SkiaSharp.SKCanvas;
global using BackendTextBoxView = Microsoft.Maui.Platform.Skia.Controls.SkiaTextBoxView;
global using BackendViewHandler = Microsoft.Maui.Platform.Skia.Handlers.SkiaViewHandler;
global using BackendLayoutHandler = Microsoft.Maui.Platform.Skia.Handlers.LayoutHandler;
global using BackendEntryHandler = Microsoft.Maui.Platform.Skia.Handlers.EntryHandler;
global using BackendEditorHandler = Microsoft.Maui.Platform.Skia.Handlers.EditorHandler;
#if IOS
global using BackendIosApplication = Microsoft.Maui.Platform.Skia.iOS.IosSkiaApplication;
#elif ANDROID
global using BackendActivity = Microsoft.Maui.Platform.Skia.Android.SkiaActivity;
#endif
#elif IMPELLER
global using BackendView = Microsoft.Maui.Platform.Impeller.ImpellerView;
global using BackendLayoutView = Microsoft.Maui.Platform.Impeller.Handlers.ImpellerLayoutView;
global using BackendRoot = Microsoft.Maui.Platform.Impeller.ImpellerRoot;
global using BackendPointerEventArgs = Microsoft.Maui.Platform.Impeller.ImpellerPointerEventArgs;
global using BackendPointerDevice = Microsoft.Maui.Platform.Impeller.ImpellerPointerDevice;
global using BackendPointerButtons = Microsoft.Maui.Platform.Impeller.ImpellerPointerButtons;
global using BackendKeyModifiers = Microsoft.Maui.Platform.Impeller.ImpellerKeyModifiers;
global using BackendTheme = Microsoft.Maui.Platform.Impeller.ImpellerTheme;
global using BackendColor = Microsoft.Maui.Platform.Impeller.RenderColor;
global using BackendCanvas = Microsoft.Maui.Platform.Impeller.ImpellerCanvas;
global using BackendGraphicsCanvas = Microsoft.Maui.Platform.Impeller.ImpellerGraphicsCanvas;
global using BackendTextBoxView = Microsoft.Maui.Platform.Impeller.Controls.ImpellerTextBoxView;
global using BackendViewHandler = Microsoft.Maui.Platform.Impeller.Handlers.ImpellerViewHandler;
global using BackendLayoutHandler = Microsoft.Maui.Platform.Impeller.Handlers.LayoutHandler;
global using BackendEntryHandler = Microsoft.Maui.Platform.Impeller.Handlers.EntryHandler;
global using BackendEditorHandler = Microsoft.Maui.Platform.Impeller.Handlers.EditorHandler;
global using BackendTextLayout = Microsoft.Maui.Platform.Impeller.Text.TextLayout;
global using BackendTextStyle = Microsoft.Maui.Platform.Impeller.Text.TextStyle;
global using BackendTextLayoutOptions = Microsoft.Maui.Platform.Impeller.Text.TextLayoutOptions;
#if IOS
global using BackendIosApplication = Microsoft.Maui.Platform.Impeller.iOS.IosImpellerApplication;
#elif ANDROID
global using BackendActivity = Microsoft.Maui.Platform.Impeller.Android.ImpellerActivity;
#endif
#elif MAUIGRAPHICS
global using BackendView = Microsoft.Maui.Platform.MauiGraphics.MgView;
global using BackendLayoutView = Microsoft.Maui.Platform.MauiGraphics.Handlers.MgLayoutView;
global using BackendRoot = Microsoft.Maui.Platform.MauiGraphics.MgRoot;
global using BackendPointerEventArgs = Microsoft.Maui.Platform.MauiGraphics.MgPointerEventArgs;
global using BackendPointerDevice = Microsoft.Maui.Platform.MauiGraphics.MgPointerDevice;
global using BackendPointerButtons = Microsoft.Maui.Platform.MauiGraphics.MgPointerButtons;
global using BackendKeyModifiers = Microsoft.Maui.Platform.MauiGraphics.MgKeyModifiers;
global using BackendTheme = Microsoft.Maui.Platform.MauiGraphics.MgTheme;
global using BackendColor = Microsoft.Maui.Platform.MauiGraphics.RenderColor;
global using BackendCanvas = Microsoft.Maui.Platform.MauiGraphics.MgCanvas;
global using BackendGraphicsCanvas = Microsoft.Maui.Platform.MauiGraphics.MgGraphicsCanvas;
global using BackendTextBoxView = Microsoft.Maui.Platform.MauiGraphics.Controls.MgTextBoxView;
global using BackendViewHandler = Microsoft.Maui.Platform.MauiGraphics.Handlers.MgViewHandler;
global using BackendLayoutHandler = Microsoft.Maui.Platform.MauiGraphics.Handlers.LayoutHandler;
global using BackendEntryHandler = Microsoft.Maui.Platform.MauiGraphics.Handlers.EntryHandler;
global using BackendEditorHandler = Microsoft.Maui.Platform.MauiGraphics.Handlers.EditorHandler;
global using BackendTextLayout = Microsoft.Maui.Platform.MauiGraphics.Text.TextLayout;
global using BackendTextStyle = Microsoft.Maui.Platform.MauiGraphics.Text.TextStyle;
global using BackendTextLayoutOptions = Microsoft.Maui.Platform.MauiGraphics.Text.TextLayoutOptions;
#if IOS
global using BackendIosApplication = Microsoft.Maui.Platform.MauiGraphics.iOS.IosMgApplication;
#elif ANDROID
global using BackendActivity = Microsoft.Maui.Platform.MauiGraphics.Android.MgActivity;
#endif
#endif

#if SKIA
using Microsoft.Maui.Platform.Skia.SkiaSharpViews;
#if IOS
using Microsoft.Maui.Platform.Skia.iOS;
#elif ANDROID
using Microsoft.Maui.Platform.Skia.Android;
#endif
#elif IMPELLER
#if IOS
using Microsoft.Maui.Platform.Impeller.iOS;
#elif ANDROID
using Microsoft.Maui.Platform.Impeller.Android;
#endif
#elif MAUIGRAPHICS
#if IOS
using Microsoft.Maui.Platform.MauiGraphics.iOS;
#elif ANDROID
using Microsoft.Maui.Platform.MauiGraphics.Android;
#endif
#endif

namespace Telepathic.Drawn;

public static class DrawnBackend
{
#if SKIA
	public const string Name = "Skia";
#elif IMPELLER
	public const string Name = "Impeller";
#elif MAUIGRAPHICS
	public const string Name = "MauiGraphics";
#endif

	/// <summary>The backend's replacement for <c>UseMauiApp&lt;App&gt;()</c>.</summary>
	public static MauiAppBuilder UseDrawnBackend(this MauiAppBuilder builder)
	{
#if SKIA && IOS
		return builder.UseMauiAppSkiaIos(_ => new App());
#elif SKIA && ANDROID
		return builder.UseMauiAppSkiaAndroid(_ => new App());
#elif IMPELLER && IOS
		return builder.UseMauiAppImpellerIos(_ => new App());
#elif IMPELLER && ANDROID
		return builder.UseMauiAppImpellerAndroid(_ => new App());
#elif MAUIGRAPHICS && IOS
		return builder.UseMauiAppMgIos(_ => new App());
#elif MAUIGRAPHICS && ANDROID
		return builder.UseMauiAppMgAndroid(_ => new App());
#endif
	}

	/// <summary>
	/// SkiaSharp views (SKCanvasView). Only the Skia backend can show them. The Impeller and Maui.Graphics heads have
	/// no SkiaSharp, and the one SkiaSharp control of the app has a plain replacement there
	/// (Pages/Controls/SkiaAnimatedGradientTextSK.cs).
	/// </summary>
	public static MauiAppBuilder UseDrawnSkiaSharpViews(this MauiAppBuilder builder)
	{
#if SKIA
		return builder.UseSkiaSharpSkia();
#else
		return builder;
#endif
	}
}
