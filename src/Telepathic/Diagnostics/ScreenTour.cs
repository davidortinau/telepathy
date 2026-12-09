#if SCREEN_TOUR
using Microsoft.Maui.Dispatching;

namespace Telepathic.Diagnostics;

/// <summary>
/// Puts the app in a known state at launch, for screenshots on a device that tools cannot tap.
/// Only in builds with <c>-p:ScreenTour=true</c>. The environment variable <c>TP_STEPS</c> holds steps that are
/// separated by ';' and run in order, one each 1.2 s:
/// <list type="bullet">
/// <item><c>theme:light</c> or <c>theme:dark</c>: sets <see cref="Application.UserAppTheme"/>.</item>
/// <item><c>toggle:0</c> or <c>toggle:1</c>: selects a segment of the theme control in the flyout footer.</item>
/// <item><c>go://projects</c>: Shell navigation to the route after "go:".</item>
/// <item><c>flyout:1</c> or <c>flyout:0</c>: opens or closes the flyout.</item>
/// <item><c>scroll:400</c>: scrolls the first ScrollView of the current page to that offset.</item>
/// <item><c>tap:120,300</c>: a touch at that point (in points). Skia builds only.</item>
/// </list>
/// </summary>
public static class ScreenTour
{
	public static void Start(AppShell shell)
	{
		if (Environment.GetEnvironmentVariable("TP_STEPS") is not { Length: > 0 } steps)
			return;
		var queue = new Queue<string>(steps.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
		var dispatcher = shell.Dispatcher;

		void Next()
		{
			if (queue.Count == 0)
			{
				Console.WriteLine($"[tour] done theme={Application.Current?.UserAppTheme} requested={Application.Current?.RequestedTheme} platform={Application.Current?.PlatformAppTheme}");
				return;
			}
			var step = queue.Dequeue();
			try
			{
				Run(shell, step);
				Console.WriteLine($"[tour] {step}");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[tour] {step} failed: {ex.GetType().Name}: {ex.Message}");
			}
			dispatcher.DispatchDelayed(TimeSpan.FromSeconds(1.2), Next);
		}

		dispatcher.DispatchDelayed(TimeSpan.FromSeconds(2), Next);
	}

	static void Run(AppShell shell, string step)
	{
		var colon = step.IndexOf(':');
		var name = colon < 0 ? step : step[..colon];
		var arg = colon < 0 ? "" : step[(colon + 1)..];
		switch (name)
		{
			case "theme":
				Application.Current!.UserAppTheme = arg == "light" ? AppTheme.Light : AppTheme.Dark;
				break;
			case "toggle":
				shell.TourSelectThemeSegment(int.Parse(arg));
				break;
			case "go":
				_ = shell.GoToAsync(arg, false).ContinueWith(t =>
				{
					if (t.Exception is { } ex)
						Console.WriteLine($"[tour] go:{arg} failed: {ex.InnerException?.Message}");
				});
				break;
			case "flyout":
				shell.FlyoutIsPresented = arg != "0";
				break;
			case "dump":
				Console.WriteLine($"[tour] flyoutBackground={(shell.FlyoutBackground as SolidColorBrush)?.Color?.ToHex() ?? shell.FlyoutBackground?.GetType().Name} flyoutBackgroundColor={shell.FlyoutBackgroundColor?.ToHex()} shellBackground={Shell.GetBackgroundColor(shell)?.ToHex()}");
				foreach (var item in shell.Items)
					Console.WriteLine($"[tour] item '{item.Title}' route={item.Route} visible={item.IsVisible} flyoutVisible={Shell.GetFlyoutItemIsVisible(item)} kind={item.GetType().Name}");
				if (shell.FlyoutHeader is View header)
				{
					Console.WriteLine($"[tour] header {header.GetType().Name} frame={header.Frame} handler={header.Handler?.GetType().Name}");
					foreach (var child in ((IVisualTreeElement)header).GetVisualChildren())
						if (child is Image image)
							Console.WriteLine($"[tour] header image source={image.Source} frame={image.Frame} loading={image.IsLoading} handler={image.Handler?.GetType().Name}");
				}
				break;
#if IOS && !SKIA
			case "hdr":
				if (shell.FlyoutHeader is View hv)
				{
					void Info(string when)
					{
						var pv = hv.Handler?.PlatformView as UIKit.UIView;
						Console.WriteLine($"[tour] hdr {when}: frame={hv.Frame} pv={pv?.Frame} hidden={pv?.Hidden} alpha={pv?.Alpha} window={(pv?.Window is not null)} super={pv?.Superview?.GetType().Name} superFrame={pv?.Superview?.Frame} superSuper={pv?.Superview?.Superview?.GetType().Name} subviews={pv?.Subviews.Length}");
					}
					Info("before");
					var platform = hv.Handler?.PlatformView as UIKit.UIView;
					switch (arg)
					{
						case "1": hv.InvalidateMeasure(); break;
						case "2":
							if (platform?.Superview is { } parent)
								hv.Arrange(new Rect(0, 0, parent.Bounds.Width, parent.Bounds.Height));
							break;
						case "3": shell.FlyoutHeaderBehavior = FlyoutHeaderBehavior.Scroll; break;
						case "4": shell.FlyoutHeader = null; shell.FlyoutHeader = hv; break;
						case "5": platform?.Superview?.SetNeedsLayout(); platform?.Superview?.LayoutIfNeeded(); break;
					}
					shell.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), () => Info("after " + arg));
				}
				break;
#endif
			case "scroll":
				if (FindScrollView(shell.CurrentPage) is { } scroll)
					_ = scroll.ScrollToAsync(0, double.Parse(arg), false);
				else
					Console.WriteLine("[tour] scroll: no ScrollView");
				break;
			case "tap":
#if SKIA
				var parts = arg.Split(',');
				var point = new Point(double.Parse(parts[0]), double.Parse(parts[1]));
				if (Application.Current!.Windows.FirstOrDefault()?.Handler?.PlatformView is Microsoft.Maui.Platform.Skia.SkiaRoot root)
				{
					var hit = root.HitTestWindow(point);
					var chain = "";
					for (var v = hit; v is not null; v = v.Parent)
						chain += $"{v.GetType().Name}({(v.VirtualView?.GetType().Name)}) < ";
					Console.WriteLine($"[tour] tap hit: {chain}");
					foreach (var ms in new[] { 50, 300, 900 })
						shell.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(ms), () =>
							Console.WriteLine($"[tour] focus +{ms}: {root.FocusedView?.GetType().Name}({root.FocusedView?.VirtualView?.GetType().Name}) enabled={(root.FocusedView?.VirtualView as VisualElement)?.IsEnabled} hitFocusable={hit?.IsFocusable} hitEnabled={(hit?.VirtualView as VisualElement)?.IsEnabled} hitOpacity={(hit?.VirtualView as VisualElement)?.Opacity}"));
					root.OnPointerPressed(99, point, Microsoft.Maui.Platform.Skia.SkiaPointerDevice.Touch, Microsoft.Maui.Platform.Skia.SkiaPointerButtons.Primary, Microsoft.Maui.Platform.Skia.SkiaKeyModifiers.None);
					shell.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () =>
						root.OnPointerReleased(99, point, Microsoft.Maui.Platform.Skia.SkiaPointerDevice.Touch, Microsoft.Maui.Platform.Skia.SkiaPointerButtons.Primary, Microsoft.Maui.Platform.Skia.SkiaKeyModifiers.None));
				}
#else
				Console.WriteLine("[tour] tap: Skia builds only");
#endif
				break;
			default:
				Console.WriteLine($"[tour] unknown step {step}");
				break;
		}
	}

	static ScrollView? FindScrollView(Element? element)
	{
		if (element is ScrollView scrollView)
			return scrollView;
		if (element is IVisualTreeElement tree)
			foreach (var child in tree.GetVisualChildren())
				if (child is Element e && FindScrollView(e) is { } found)
					return found;
		return null;
	}
}
#endif
