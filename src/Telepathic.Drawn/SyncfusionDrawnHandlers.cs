using System.ComponentModel;
using Microsoft.Maui.Graphics;
#if SKIA
using Microsoft.Maui.Platform.Skia;
using Microsoft.Maui.Platform.Skia.Controls;
using Microsoft.Maui.Platform.Skia.Handlers;
using SkiaSharp;
#elif IMPELLER
using Microsoft.Maui.Platform.Impeller;
using Microsoft.Maui.Platform.Impeller.Handlers;
using Microsoft.Maui.Platform.Impeller.Text;
using SfDrawCanvas = Microsoft.Maui.Platform.Impeller.ImpellerGraphicsCanvas;
#elif MAUIGRAPHICS
using Microsoft.Maui.Platform.MauiGraphics;
using Microsoft.Maui.Platform.MauiGraphics.Handlers;
using Microsoft.Maui.Platform.MauiGraphics.Text;
using SfDrawCanvas = Microsoft.Maui.Platform.MauiGraphics.MgGraphicsCanvas;
#endif
using Syncfusion.Maui.Toolkit;
using Syncfusion.Maui.Toolkit.Graphics.Internals;
using Syncfusion.Maui.Toolkit.Internals;
using Telepathic.Skia.SyncfusionHooks;
using ITextElement = Syncfusion.Maui.Toolkit.Graphics.Internals.ITextElement;
using SfPointerEventArgs = Syncfusion.Maui.Toolkit.Internals.PointerEventArgs;

namespace Telepathic.Drawn;

// The portable Syncfusion toolkit build ships handlers that throw. These draw Syncfusion's IDrawable
// content with the drawn backend of the head (Skia, Impeller or Microsoft.Maui.Graphics; the names that start
// with "Backend" are in Backend.cs) instead. SfView reaches its handler only through `as SfViewHandler`,
// so these handlers resync children on layout and redraw on property changes by themselves.
//
// The portable build also has no text and no touch:
// - Its methods that measure and draw text are stubs that throw. The build changes them to call
//   Telepathic.Skia.SyncfusionHooks (Syncfusion.targets in this folder), and PortableText below does the work.
// - Its TouchDetector gets no events. The handlers give the pointer events of their backend node to the control
//   (SfTouch below).
public static class SyncfusionDrawnHandlers
{
	public static IMauiHandlersCollection AddSyncfusionDrawnHandlers(this IMauiHandlersCollection handlers)
	{
		PortableHooks.TextMeasurerFactory = static () => new PortableTextMeasurer();
		PortableHooks.DrawTextAtPoint = PortableText.Draw;
		PortableHooks.DrawTextInRect = PortableText.Draw;
		handlers.AddHandler(typeof(IDrawableLayout), typeof(SfDrawableLayoutDrawnHandler));
		handlers.AddHandler(typeof(IDrawableView), typeof(SfDrawableViewDrawnHandler));

		// A text field in an SfTextInputLayout has the outline of the layout. The drawn text box of the backend has
		// its own frame, which the native text field does not have: without this, there are two outlines.
		// (The drawn picker field has no such switch. See docs/skia-backend-report.md.)
		BackendEntryHandler.Mapper.AppendToMapping("SfTextInputLayoutContent", static (handler, entry) => HideFrameInTextInputLayout(handler.PlatformView, entry));
		BackendEditorHandler.Mapper.AppendToMapping("SfTextInputLayoutContent", static (handler, editor) => HideFrameInTextInputLayout(handler.PlatformView, editor));
		return handlers;
	}

	static void HideFrameInTextInputLayout(object? platformView, object view)
	{
		if (platformView is not BackendTextBoxView box)
			return;
		for (var parent = (view as Element)?.Parent; parent is not null; parent = parent.Parent)
			if (parent is Syncfusion.Maui.Toolkit.TextInputLayout.SfTextInputLayout)
			{
				box.ShowFrame = false;
				return;
			}
	}

	static readonly HashSet<string> s_reported = new();

	/// <summary>Writes a failed Draw to the console one time for each control type and exception type, not on each frame.</summary>
	internal static void ReportDrawFailure(object drawable, Exception exception)
	{
		var key = drawable.GetType().Name + ":" + exception.GetType().Name;
		lock (s_reported)
			if (!s_reported.Add(key))
				return;
		Console.WriteLine($"[sf-drawn] {drawable.GetType().Name}.Draw failed (reported one time): {exception}");
	}
}

// ── Portable stubs: text ─────────────────────────────────────────────────────────────────────────────────────────

#if SKIA
/// <summary>Text for the Syncfusion controls, with the fonts of the Skia backend.</summary>
static class PortableText
{
	const double DefaultFontSize = 14;

	public static SKFont Font(string? family, double size, FontAttributes attributes)
	{
		var typeface = SkiaFonts.Resolve(string.IsNullOrEmpty(family) ? null : family, attributes.HasFlag(FontAttributes.Bold) ? 700 : 400, attributes.HasFlag(FontAttributes.Italic));
		return new SKFont(typeface, (float)(size > 0 && !double.IsNaN(size) ? size : DefaultFontSize)) { Subpixel = true };
	}

	public static SKFont Font(ITextElement element)
		=> Font(string.IsNullOrEmpty(element.FontFamily) ? element.Font.Family : element.FontFamily, element.FontSize, element.FontAttributes);

	public static float LineHeight(SKFont font)
	{
		var metrics = font.Metrics;
		return metrics.Descent - metrics.Ascent + metrics.Leading;
	}

	/// <summary>Lines of the text that are not wider than <paramref name="width"/> (breaks at spaces; a long word stays on one line).</summary>
	public static List<string> Wrap(string text, SKFont font, double width)
	{
		var lines = new List<string>();
		foreach (var paragraph in text.Split('\n'))
		{
			if (double.IsInfinity(width) || width <= 0 || font.MeasureText(paragraph) <= width)
			{
				lines.Add(paragraph);
				continue;
			}
			var line = "";
			foreach (var word in paragraph.Split(' '))
			{
				var candidate = line.Length == 0 ? word : line + " " + word;
				if (line.Length > 0 && font.MeasureText(candidate) > width)
				{
					lines.Add(line);
					line = word;
				}
				else
				{
					line = candidate;
				}
			}
			lines.Add(line);
		}
		return lines;
	}

	public static Size Measure(string? text, SKFont font, double width = double.PositiveInfinity)
	{
		if (string.IsNullOrEmpty(text))
			return new Size(0, LineHeight(font));
		var lines = Wrap(text, font, width);
		var widest = 0f;
		foreach (var line in lines)
			widest = Math.Max(widest, font.MeasureText(line));
		return new Size(Math.Ceiling(widest), Math.Ceiling(lines.Count * LineHeight(font)));
	}

	/// <summary>The platform builds of Syncfusion draw the text with its top left corner at (x, y).</summary>
	public static void Draw(ICanvas canvas, string value, float x, float y, ITextElement element)
	{
		if (string.IsNullOrEmpty(value) || SkCanvas(canvas) is not { } target)
			return;
		using var font = Font(element);
		using var paint = Paint(element);
		var top = y;
		foreach (var line in Wrap(value, font, double.PositiveInfinity))
		{
			target.DrawText(line, x, top - font.Metrics.Ascent, SKTextAlign.Left, font, paint);
			top += LineHeight(font);
		}
	}

	public static void Draw(ICanvas canvas, string value, Rect rect, HorizontalAlignment horizontal, VerticalAlignment vertical, ITextElement element)
	{
		if (string.IsNullOrEmpty(value) || SkCanvas(canvas) is not { } target)
			return;
		using var font = Font(element);
		using var paint = Paint(element);
		var lines = Wrap(value, font, rect.Width);
		var lineHeight = LineHeight(font);
		var height = lines.Count * lineHeight;
		var top = vertical switch
		{
			VerticalAlignment.Center => rect.Y + (rect.Height - height) / 2,
			VerticalAlignment.Bottom => rect.Bottom - height,
			_ => rect.Y,
		};
		foreach (var line in lines)
		{
			var width = font.MeasureText(line);
			var left = horizontal switch
			{
				HorizontalAlignment.Center => rect.X + (rect.Width - width) / 2,
				HorizontalAlignment.Right => rect.Right - width,
				_ => rect.X,
			};
			target.DrawText(line, (float)left, (float)top - font.Metrics.Ascent, SKTextAlign.Left, font, paint);
			top += lineHeight;
		}
	}

	static SKCanvas? SkCanvas(ICanvas canvas) => (canvas as Microsoft.Maui.Graphics.Skia.SkiaCanvas)?.Canvas;

	public static Size Measure(string? text, string? family, double size, FontAttributes attributes, double width)
	{
		using var font = Font(family, size, attributes);
		return Measure(text, font, width);
	}

	public static Size Measure(string? text, ITextElement element, double width)
	{
		using var font = Font(element);
		return Measure(text, font, width);
	}

	static SKPaint Paint(ITextElement element)
	{
		var color = element.TextColor ?? Colors.Black;
		return new SKPaint
		{
			IsAntialias = true,
			Color = new SKColor((byte)(color.Red * 255), (byte)(color.Green * 255), (byte)(color.Blue * 255), (byte)(color.Alpha * 255)),
		};
	}
}
#else
/// <summary>Text for the Syncfusion controls, with the text layout of the backend (shaping, fallback fonts).</summary>
static class PortableText
{
	const float DefaultFontSize = 14;

	static BackendTextStyle Style(string? family, double size, FontAttributes attributes, Color? color = null)
	{
		color ??= Colors.Black;
		return new BackendTextStyle
		{
			FontFamily = string.IsNullOrEmpty(family) ? null : family,
			FontSize = size > 0 && !double.IsNaN(size) ? (float)size : DefaultFontSize,
			FontWeight = attributes.HasFlag(FontAttributes.Bold) ? 700 : 400,
			Italic = attributes.HasFlag(FontAttributes.Italic),
			Color = new BackendColor((byte)(color.Red * 255), (byte)(color.Green * 255), (byte)(color.Blue * 255), (byte)(color.Alpha * 255)),
			AutoScale = false,
		};
	}

	static BackendTextStyle Style(ITextElement element)
		=> Style(string.IsNullOrEmpty(element.FontFamily) ? element.Font.Family : element.FontFamily, element.FontSize, element.FontAttributes, element.TextColor);

	static BackendTextLayout Layout(string text, BackendTextStyle style, double width = double.PositiveInfinity, TextAlignment alignment = TextAlignment.Start)
		=> new(text, style, new BackendTextLayoutOptions
		{
			MaxWidth = double.IsInfinity(width) || double.IsNaN(width) || width <= 0 ? float.PositiveInfinity : (float)width,
			Alignment = alignment,
		});

	static Size Measure(string? text, BackendTextStyle style, double width)
	{
		// As the platforms: text that is empty has no width and the height of one line.
		if (string.IsNullOrEmpty(text))
			return new Size(0, Math.Ceiling(Layout("X", style).Size.Height));
		var size = Layout(text, style, width).Size;
		return new Size(Math.Ceiling(size.Width), Math.Ceiling(size.Height));
	}

	public static Size Measure(string? text, string? family, double size, FontAttributes attributes, double width)
		=> Measure(text, Style(family, size, attributes), width);

	public static Size Measure(string? text, ITextElement element, double width)
		=> Measure(text, Style(element), width);

	/// <summary>The platform builds of Syncfusion draw the text with its top left corner at (x, y).</summary>
	public static void Draw(ICanvas canvas, string value, float x, float y, ITextElement element)
	{
		if (string.IsNullOrEmpty(value) || (canvas as BackendGraphicsCanvas)?.Canvas is not { } target)
			return;
		var layout = Layout(value, Style(element));
		layout.Draw(target, x, y, (float)layout.Size.Width);
	}

	public static void Draw(ICanvas canvas, string value, Rect rect, HorizontalAlignment horizontal, VerticalAlignment vertical, ITextElement element)
	{
		if (string.IsNullOrEmpty(value) || (canvas as BackendGraphicsCanvas)?.Canvas is not { } target)
			return;
		var layout = Layout(value, Style(element), rect.Width, horizontal switch
		{
			HorizontalAlignment.Center => TextAlignment.Center,
			HorizontalAlignment.Right => TextAlignment.End,
			_ => TextAlignment.Start,
		});
		var height = layout.Size.Height;
		var top = vertical switch
		{
			VerticalAlignment.Center => rect.Y + (rect.Height - height) / 2,
			VerticalAlignment.Bottom => rect.Bottom - height,
			_ => rect.Y,
		};
		layout.Draw(target, (float)rect.X, (float)top, (float)rect.Width);
	}
}
#endif

sealed class PortableTextMeasurer : ITextMeasurer
{
	public Size MeasureText(string text, float textSize, FontAttributes attributes = FontAttributes.None, string? fontFamily = null)
		=> PortableText.Measure(text, fontFamily, textSize, attributes, double.PositiveInfinity);

	public Size MeasureText(string text, ITextElement textElement)
		=> PortableText.Measure(text, textElement, double.PositiveInfinity);

	public Size MeasureText(string text, double width, ITextElement textElement)
		=> PortableText.Measure(text, textElement, width);
}

// ── Portable stubs: touch ────────────────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Gives the pointer events of a backend node to the Syncfusion control that the node draws, and to the Syncfusion
/// controls above it: the touch listener of each gets each event, and the tap listener of each gets a press and a
/// release at one place. (On the platforms, each of these controls has its own recognizers, and all of them see a
/// touch in the innermost one. In the drawn backends, only the node that handles the press gets the release.)
/// </summary>
sealed class SfTouch(BackendView node, Func<object?> control, Action redraw)
{
	const double TapSlop = 10;
	Point? _pressedAt;

	public void Attach()
	{
		// A plain container node is not a target of the hit test. A control that listens for touch must be one.
		if (control() is ITouchListener or ITapGestureListener)
			node.HandlesInput = true;
		// A scroll view above the control can take a drag that starts on it. The control then gets Cancelled.
		node.YieldsDragToAncestors = true;
		node.PointerPressed += OnPressed;
		node.PointerMoved += OnMoved;
		node.PointerReleased += OnReleased;
		node.PointerCanceled += OnCanceled;
	}

	public void Detach()
	{
		node.PointerPressed -= OnPressed;
		node.PointerMoved -= OnMoved;
		node.PointerReleased -= OnReleased;
		node.PointerCanceled -= OnCanceled;
	}

	void OnPressed(object? sender, BackendPointerEventArgs e)
	{
		if (e.Handled)
			return;
		_pressedAt = e.GetPosition(node);
		Send(e, PointerActions.Pressed);
		// The release goes only to the node that handled the press.
		if (Targets().Any())
			e.Handled = true;
	}

	void OnMoved(object? sender, BackendPointerEventArgs e) => Send(e, PointerActions.Moved);

	void OnReleased(object? sender, BackendPointerEventArgs e)
	{
		var position = e.GetPosition(node);
		Send(e, PointerActions.Released);
		if (_pressedAt is { } start && start.Distance(position) <= TapSlop)
		{
			foreach (var (target, targetNode) in Targets().ToList())
			{
				if (target is not ITapGestureListener tap)
					continue;
				try
				{
					tap.OnTap(new TapEventArgs(e.GetPosition(targetNode), 1));
				}
				catch (Exception ex)
				{
					Console.WriteLine($"[sf-drawn] {tap.GetType().Name}.OnTap failed: {ex}");
				}
			}
		}
		_pressedAt = null;
	}

	void OnCanceled(object? sender, BackendPointerEventArgs e)
	{
		_pressedAt = null;
		Send(e, PointerActions.Cancelled);
	}

	/// <summary>The control of this node, then the Syncfusion controls of the nodes above it, innermost first.</summary>
	IEnumerable<(object Control, BackendView Node)> Targets()
	{
		if (control() is { } own and (ITouchListener or ITapGestureListener))
			yield return (own, node);
		for (var parent = node.Parent; parent is not null; parent = parent.Parent)
			if (parent is SfDrawableLayoutNode or SfDrawableViewNode && parent.VirtualView is { } view and (ITouchListener or ITapGestureListener))
				yield return (view, parent);
	}

	void Send(BackendPointerEventArgs e, PointerActions action)
	{
		redraw();
		foreach (var (target, targetNode) in Targets().ToList())
		{
			if (target is not ITouchListener listener)
				continue;
			try
			{
				listener.OnTouch(new SfPointerEventArgs(e.PointerId, action, e.GetPosition(targetNode)));
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[sf-drawn] {listener.GetType().Name}.OnTouch failed: {ex}");
			}
		}
	}
}

#if SKIA
// Maui.Graphics.Skia converts PathOperation.Arc with SKPathBuilder.AddArc, which starts a new contour.
// CoreGraphics and Android connect the arc to the current point, and Syncfusion's ring segments depend
// on that. This canvas joins a partial arc to the current point like the native canvases do.
sealed class SfDrawCanvas : SkiaGraphicsCanvas
{
	protected override void PlatformDrawPath(PathF path)
	{
		using var platformPath = ToSkiaPath(path);
		Canvas.DrawPath(platformPath, CurrentState.StrokePaintWithAlpha);
	}

	public override void FillPath(PathF path, WindingMode windingMode)
	{
		using var platformPath = ToSkiaPath(path, windingMode);
		Canvas.DrawPath(platformPath, CurrentState.FillPaintWithAlpha);
	}

	public override void ClipPath(PathF path, WindingMode windingMode = WindingMode.NonZero)
	{
		using var platformPath = ToSkiaPath(path, windingMode);
		Canvas.ClipPath(platformPath);
	}

	static SKPath ToSkiaPath(PathF path, WindingMode windingMode = WindingMode.NonZero)
	{
		using var builder = new SKPathBuilder();
		var pointIndex = 0;
		var arcAngleIndex = 0;
		var arcClockwiseIndex = 0;
		var hasCurrentPoint = false;
		foreach (var type in path.SegmentTypes)
		{
			switch (type)
			{
				case PathOperation.Move:
					builder.MoveTo(path[pointIndex].X, path[pointIndex].Y);
					pointIndex++;
					hasCurrentPoint = true;
					break;
				case PathOperation.Line:
					builder.LineTo(path[pointIndex].X, path[pointIndex].Y);
					pointIndex++;
					hasCurrentPoint = true;
					break;
				case PathOperation.Quad:
					builder.QuadTo(path[pointIndex].X, path[pointIndex].Y, path[pointIndex + 1].X, path[pointIndex + 1].Y);
					pointIndex += 2;
					hasCurrentPoint = true;
					break;
				case PathOperation.Cubic:
					builder.CubicTo(path[pointIndex].X, path[pointIndex].Y, path[pointIndex + 1].X, path[pointIndex + 1].Y, path[pointIndex + 2].X, path[pointIndex + 2].Y);
					pointIndex += 3;
					hasCurrentPoint = true;
					break;
				case PathOperation.Arc:
					var topLeft = path[pointIndex++];
					var bottomRight = path[pointIndex++];
					var startAngle = path.GetArcAngle(arcAngleIndex++);
					var endAngle = path.GetArcAngle(arcAngleIndex++);
					var clockwise = path.GetArcClockwise(arcClockwiseIndex++);
					while (startAngle < 0)
						startAngle += 360;
					while (endAngle < 0)
						endAngle += 360;
					var rect = new SKRect(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
					var sweep = GeometryUtil.GetSweep(startAngle, endAngle, clockwise);
					if (!clockwise)
						sweep *= -1;
					// A full circle is its own contour, as in the original conversion.
					if (hasCurrentPoint && Math.Abs(sweep) < 359.99f)
						builder.ArcTo(rect, -startAngle, sweep, false);
					else
						builder.AddArc(rect, -startAngle, sweep);
					hasCurrentPoint = true;
					break;
				case PathOperation.Close:
					builder.Close();
					hasCurrentPoint = false;
					break;
			}
		}
		var result = builder.Detach();
		result.FillType = windingMode == WindingMode.NonZero ? SKPathFillType.Winding : SKPathFillType.EvenOdd;
		return result;
	}
}
#endif
// The Impeller and Maui.Graphics backends connect an arc to the current point by themselves (RenderPath.FromPathF),
// so SfDrawCanvas is the canvas of the backend there (the using directives at the top).

sealed class SfDrawableLayoutNode : BackendLayoutView
{
	readonly SfDrawCanvas _canvas = new();

	public IDrawableLayout? Layout { get; set; }

	protected override void OnDraw(BackendCanvas canvas)
	{
		if (Layout?.DrawingOrder == DrawingOrder.BelowContent)
			DrawLayout(canvas);
	}

	protected override void OnDrawOverlay(BackendCanvas canvas)
	{
		if (Layout?.DrawingOrder == DrawingOrder.AboveContent)
			DrawLayout(canvas);
	}

	void DrawLayout(BackendCanvas canvas)
	{
		if (Layout is null || Width <= 0 || Height <= 0)
			return;
		var save = canvas.Save();
		_canvas.Canvas = canvas;
		try
		{
			Layout.Draw(_canvas, new RectF(0, 0, (float)Width, (float)Height));
		}
		catch (Exception ex)
		{
			SyncfusionDrawnHandlers.ReportDrawFailure(Layout, ex);
		}
		finally
		{
			_canvas.Canvas = null;
			canvas.RestoreToCount(save);
		}
	}
}

// Syncfusion asks for redraws through handler types that this backend cannot be (their Invalidate methods
// are not virtual), and its animations call those methods every frame. As a replacement, a node redraws on
// every frame for a short time after a change (connect, layout, property change, or touch).
sealed class RedrawWindow(BackendView view)
{
	static readonly TimeSpan Duration = TimeSpan.FromSeconds(1.5);
	DateTime _until;
	DateTime _requested;

	public void Kick()
	{
		view.Invalidate();
		var now = DateTime.UtcNow;
		_until = now + Duration;
		if (now - _requested > TimeSpan.FromMilliseconds(250))
			Request(now);
	}

	void Request(DateTime now)
	{
		_requested = now;
		view.RequestAnimationFrame(OnFrame);
	}

	void OnFrame(TimeSpan _)
	{
		view.Invalidate();
		var now = DateTime.UtcNow;
		_requested = default;
		if (now < _until)
			Request(now);
	}
}

public sealed class SfDrawableLayoutDrawnHandler : BackendLayoutHandler
{
	RedrawWindow? _redraw;
	SfTouch? _touch;

	protected override BackendLayoutView CreatePlatformView() => new SfDrawableLayoutNode();

	protected override void ConnectHandler(BackendLayoutView platformView)
	{
		base.ConnectHandler(platformView);
		((SfDrawableLayoutNode)platformView).Layout = VirtualView as IDrawableLayout;
		_redraw = new RedrawWindow(platformView);
		platformView.PreviewPointerPressed += OnPointer;
		_touch = new SfTouch(platformView, () => VirtualView, () => _redraw?.Kick());
		_touch.Attach();
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged += OnPropertyChanged;
	}

	protected override void DisconnectHandler(BackendLayoutView platformView)
	{
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged -= OnPropertyChanged;
		platformView.PreviewPointerPressed -= OnPointer;
		_touch?.Detach();
		_touch = null;
		((SfDrawableLayoutNode)platformView).Layout = null;
		base.DisconnectHandler(platformView);
	}

	void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => _redraw?.Kick();

	void OnPointer(object? sender, BackendPointerEventArgs e) => _redraw?.Kick();

	public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
	{
		SyncChildren();
		return base.GetDesiredSize(widthConstraint, heightConstraint);
	}

	public override void PlatformArrange(Rect frame)
	{
		SyncChildren();
		base.PlatformArrange(frame);
		_redraw?.Kick();
	}

	// SfView adds and removes children without telling a handler that is not an SfViewHandler.
	void SyncChildren()
	{
		var nodes = PlatformView.Children;
		var count = VirtualView.Count;
		var same = nodes.Count == count;
		for (var i = 0; same && i < count; i++)
			same = ReferenceEquals(VirtualView[i].Handler?.PlatformView, nodes[i]);
		if (same)
			return;

		// A node that leaves the tree loses the focus and its pointer capture, so the nodes that stay are not removed:
		// a text field in an SfTextInputLayout must keep the focus when the layout changes its children.
		var wanted = new List<BackendView>(count);
		for (var i = 0; i < count; i++)
			wanted.Add(ToPlatform(VirtualView[i]));
		for (var i = nodes.Count - 1; i >= 0; i--)
			if (!wanted.Contains(nodes[i]))
				PlatformView.RemoveAt(i);
		for (var i = 0; i < wanted.Count; i++)
		{
			if (i < nodes.Count && ReferenceEquals(nodes[i], wanted[i]))
				continue;
			for (var j = nodes.Count - 1; j > i; j--)
				if (ReferenceEquals(nodes[j], wanted[i]))
					PlatformView.RemoveAt(j);
			PlatformView.Insert(i, wanted[i]);
		}
	}
}

sealed class SfDrawableViewNode : BackendView
{
	readonly SfDrawCanvas _canvas = new();

	public IDrawable? Drawable { get; set; }

	protected override void OnDraw(BackendCanvas canvas)
	{
		if (Drawable is null || Width <= 0 || Height <= 0)
			return;
		var save = canvas.Save();
		_canvas.Canvas = canvas;
		try
		{
			Drawable.Draw(_canvas, new RectF(0, 0, (float)Width, (float)Height));
		}
		catch (Exception ex)
		{
			SyncfusionDrawnHandlers.ReportDrawFailure(Drawable, ex);
		}
		finally
		{
			_canvas.Canvas = null;
			canvas.RestoreToCount(save);
		}
	}
}

public sealed class SfDrawableViewDrawnHandler :
#if SKIA
	SkiaViewHandler<IDrawableView, BackendView>
#elif IMPELLER
	ImpellerViewHandler<IDrawableView, BackendView>
#elif MAUIGRAPHICS
	MgViewHandler<IDrawableView, BackendView>
#endif
{
	public SfDrawableViewDrawnHandler() : base(BackendViewHandler.ViewMapper)
	{
	}

	RedrawWindow? _redraw;
	SfTouch? _touch;

	protected override BackendView CreatePlatformView() => new SfDrawableViewNode();

	protected override void ConnectHandler(BackendView platformView)
	{
		base.ConnectHandler(platformView);
		((SfDrawableViewNode)platformView).Drawable = VirtualView;
		_redraw = new RedrawWindow(platformView);
		_touch = new SfTouch(platformView, () => VirtualView, () => _redraw?.Kick());
		_touch.Attach();
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged += OnPropertyChanged;
	}

	protected override void DisconnectHandler(BackendView platformView)
	{
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged -= OnPropertyChanged;
		_touch?.Detach();
		_touch = null;
		((SfDrawableViewNode)platformView).Drawable = null;
		base.DisconnectHandler(platformView);
	}

	void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => _redraw?.Kick();

	public override void PlatformArrange(Rect frame)
	{
		base.PlatformArrange(frame);
		_redraw?.Kick();
	}
}
