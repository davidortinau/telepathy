using CommunityToolkit.Maui;

namespace Telepathic.Utilities;

/// <summary>
/// A theme color for a <see cref="FontImageSource"/> that is a resource.
/// <para>
/// A FontImageSource in a ResourceDictionary is not in the element tree. An app theme binding on its Color then does
/// not get all changes of <see cref="Application.UserAppTheme"/>: the icon keeps the color of an earlier theme (seen
/// with .NET MAUI 11.0.10 on iOS, and with the Skia backend). This attached property sets the color directly, at the
/// start and on each change of the theme.
/// </para>
/// <code>&lt;FontImageSource x:Key="IconDashboard" utilities:ThemedIcon.Color="{StaticResource OnBackground}" ... /&gt;</code>
/// </summary>
public static class ThemedIcon
{
	public static readonly BindableProperty ColorProperty = BindableProperty.CreateAttached(
		"Color", typeof(AppThemeColor), typeof(ThemedIcon), null, propertyChanged: OnColorChanged);

	public static AppThemeColor? GetColor(BindableObject icon) => (AppThemeColor?)icon.GetValue(ColorProperty);

	public static void SetColor(BindableObject icon, AppThemeColor? value) => icon.SetValue(ColorProperty, value);

	static readonly List<WeakReference<FontImageSource>> s_icons = new();
	static Application? s_application;

	static void OnColorChanged(BindableObject bindable, object oldValue, object newValue)
	{
		if (bindable is not FontImageSource icon)
			return;
		lock (s_icons)
			s_icons.Add(new WeakReference<FontImageSource>(icon));
		if (Application.Current is { } application && !ReferenceEquals(application, s_application))
		{
			s_application = application;
			application.RequestedThemeChanged += (_, _) => ApplyAll();
		}
		Apply(icon);
	}

	static void ApplyAll()
	{
		List<FontImageSource> icons = new();
		lock (s_icons)
		{
			s_icons.RemoveAll(reference => !reference.TryGetTarget(out _));
			foreach (var reference in s_icons)
				if (reference.TryGetTarget(out var icon))
					icons.Add(icon);
		}
		foreach (var icon in icons)
			Apply(icon);
	}

	static void Apply(FontImageSource icon)
	{
		if (GetColor(icon) is not { } color)
			return;
		var dark = (Application.Current?.RequestedTheme ?? AppTheme.Light) == AppTheme.Dark;
		if ((dark ? color.Dark : color.Light) is { } value && !Equals(icon.Color, value))
			icon.Color = value;
	}
}
