using System.ComponentModel;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform.Skia;
using Microsoft.Maui.Platform.Skia.Controls;
using Microsoft.Maui.Platform.Skia.Handlers;
using SkiaSharp;
using Syncfusion.Maui.Toolkit;
using Syncfusion.Maui.Toolkit.Graphics.Internals;

namespace Telepathic.Skia;

// The portable Syncfusion toolkit build ships handlers that throw. These draw Syncfusion's IDrawable
// content with the Skia backend instead. SfView reaches its handler only through `as SfViewHandler`,
// so these handlers resync children on layout and redraw on property changes by themselves.
public static class SyncfusionSkiaHandlers
{
	public static IMauiHandlersCollection AddSyncfusionSkiaHandlers(this IMauiHandlersCollection handlers)
	{
		handlers.AddHandler(typeof(IDrawableLayout), typeof(SfDrawableLayoutSkiaHandler));
		handlers.AddHandler(typeof(IDrawableView), typeof(SfDrawableViewSkiaHandler));
		return handlers;
	}
}

// Maui.Graphics.Skia converts PathOperation.Arc with SKPathBuilder.AddArc, which starts a new contour.
// CoreGraphics and Android connect the arc to the current point, and Syncfusion's ring segments depend
// on that. This canvas joins a partial arc to the current point like the native canvases do.
sealed class ConnectedArcCanvas : SkiaGraphicsCanvas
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

sealed class SfDrawableLayoutNode : SkiaLayoutView
{
	readonly ConnectedArcCanvas _canvas = new();

	public IDrawableLayout? Layout { get; set; }

	protected override void OnDraw(SKCanvas canvas)
	{
		if (Layout?.DrawingOrder == DrawingOrder.BelowContent)
			DrawLayout(canvas);
	}

	protected override void OnDrawOverlay(SKCanvas canvas)
	{
		if (Layout?.DrawingOrder == DrawingOrder.AboveContent)
			DrawLayout(canvas);
	}

	void DrawLayout(SKCanvas canvas)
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
			Console.WriteLine($"[sf-skia] {Layout.GetType().Name}.Draw failed: {ex}");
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
sealed class RedrawWindow(SkiaView view)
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

public sealed class SfDrawableLayoutSkiaHandler : LayoutHandler
{
	RedrawWindow? _redraw;

	protected override SkiaLayoutView CreatePlatformView() => new SfDrawableLayoutNode();

	protected override void ConnectHandler(SkiaLayoutView platformView)
	{
		base.ConnectHandler(platformView);
		((SfDrawableLayoutNode)platformView).Layout = VirtualView as IDrawableLayout;
		_redraw = new RedrawWindow(platformView);
		platformView.PreviewPointerPressed += OnPointer;
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged += OnPropertyChanged;
	}

	protected override void DisconnectHandler(SkiaLayoutView platformView)
	{
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged -= OnPropertyChanged;
		platformView.PreviewPointerPressed -= OnPointer;
		((SfDrawableLayoutNode)platformView).Layout = null;
		base.DisconnectHandler(platformView);
	}

	void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => _redraw?.Kick();

	void OnPointer(object? sender, SkiaPointerEventArgs e) => _redraw?.Kick();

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
		PlatformView.Clear();
		for (var i = 0; i < count; i++)
			PlatformView.Add(ToPlatform(VirtualView[i]));
	}
}

sealed class SfDrawableViewNode : SkiaView
{
	readonly ConnectedArcCanvas _canvas = new();

	public IDrawable? Drawable { get; set; }

	protected override void OnDraw(SKCanvas canvas)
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
			Console.WriteLine($"[sf-skia] {Drawable.GetType().Name}.Draw failed: {ex}");
		}
		finally
		{
			_canvas.Canvas = null;
			canvas.RestoreToCount(save);
		}
	}
}

public sealed class SfDrawableViewSkiaHandler : SkiaViewHandler<IDrawableView, SkiaView>
{
	public SfDrawableViewSkiaHandler() : base(SkiaViewHandler.ViewMapper)
	{
	}

	RedrawWindow? _redraw;

	protected override SkiaView CreatePlatformView() => new SfDrawableViewNode();

	protected override void ConnectHandler(SkiaView platformView)
	{
		base.ConnectHandler(platformView);
		((SfDrawableViewNode)platformView).Drawable = VirtualView;
		_redraw = new RedrawWindow(platformView);
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged += OnPropertyChanged;
	}

	protected override void DisconnectHandler(SkiaView platformView)
	{
		if (VirtualView is INotifyPropertyChanged npc)
			npc.PropertyChanged -= OnPropertyChanged;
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
