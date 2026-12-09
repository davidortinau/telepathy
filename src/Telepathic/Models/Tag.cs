using System.Text.Json.Serialization;
using CommunityToolkit.Maui.Core.Extensions;

namespace Telepathic.Models;

public class Tag
{
	public int ID { get; set; }
	public string Title { get; set; } = string.Empty;
	public string Color { get; set; } = "#FF0000";

	[JsonIgnore]
	public Brush ColorBrush
	{
		get
		{
			return new SolidColorBrush(Microsoft.Maui.Graphics.Color.FromArgb(Color));
		}
	}

	[JsonIgnore]
	public Color DisplayColor
	{
		get
		{
			return Microsoft.Maui.Graphics.Color.FromArgb(Color);
		}
	}

	/// <summary>A text color that can be read on <see cref="DisplayColor"/>: dark on a light tag, light on a dark tag.</summary>
	[JsonIgnore]
	public Color DisplayTextColor
	{
		get
		{
			var color = DisplayColor;
			static double Linear(float channel) => channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
			var luminance = 0.2126 * Linear(color.Red) + 0.7152 * Linear(color.Green) + 0.0722 * Linear(color.Blue);
			return luminance > 0.5 ? Microsoft.Maui.Graphics.Color.FromArgb("#1E1E1E") : Colors.White;
		}
	}

	[JsonIgnore]
	public Color DisplayDarkColor
	{
		get
		{
			return DisplayColor.WithBlackKey(0.8);
		}
	}

	[JsonIgnore]
	public Color DisplayLightColor
	{
		get
		{
			return DisplayColor.WithBlackKey(0.2);
		}
	}

	[JsonIgnore]
	public bool IsSelected { get; set; }
}