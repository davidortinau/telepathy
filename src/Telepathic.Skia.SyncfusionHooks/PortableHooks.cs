using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Toolkit.Graphics.Internals;
using ITextElement = Syncfusion.Maui.Toolkit.Graphics.Internals.ITextElement;

namespace Telepathic.Skia.SyncfusionHooks;

/// <summary>
/// The portable build of Syncfusion.Maui.Toolkit (lib/net10.0) has stubs that throw NotImplementedException where
/// its platform builds measure and draw text. The build of a Skia head changes those stubs to call the methods of
/// this class (tools/SyncfusionSkiaPatch), and the head sets the delegates at startup
/// (SyncfusionSkiaHandlers.AddSyncfusionSkiaHandlers).
/// </summary>
public static class PortableHooks
{
	/// <summary>Replaces TextMeasurer.CreateTextMeasurer().</summary>
	public static Func<ITextMeasurer>? TextMeasurerFactory { get; set; }

	/// <summary>Replaces CanvasExtensions.DrawText(canvas, value, x, y, textElement).</summary>
	public static Action<ICanvas, string, float, float, ITextElement>? DrawTextAtPoint { get; set; }

	/// <summary>Replaces CanvasExtensions.DrawText(canvas, value, rect, horizontalAlignment, verticalAlignment, textElement).</summary>
	public static Action<ICanvas, string, Rect, HorizontalAlignment, VerticalAlignment, ITextElement>? DrawTextInRect { get; set; }

	public static ITextMeasurer CreateTextMeasurer()
		=> TextMeasurerFactory?.Invoke() ?? throw new NotImplementedException("PortableHooks.TextMeasurerFactory is not set.");

	public static void DrawText(ICanvas canvas, string value, float x, float y, ITextElement textElement)
	{
		if (DrawTextAtPoint is null)
			throw new NotImplementedException("PortableHooks.DrawTextAtPoint is not set.");
		DrawTextAtPoint(canvas, value, x, y, textElement);
	}

	public static void DrawText(ICanvas canvas, string value, Rect rect, HorizontalAlignment horizontalAlignment, VerticalAlignment verticalAlignment, ITextElement textElement)
	{
		if (DrawTextInRect is null)
			throw new NotImplementedException("PortableHooks.DrawTextInRect is not set.");
		DrawTextInRect(canvas, value, rect, horizontalAlignment, verticalAlignment, textElement);
	}
}
