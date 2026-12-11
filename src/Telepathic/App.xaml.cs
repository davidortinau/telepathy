namespace Telepathic;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
#if DRAWN
		RequestedThemeChanged += (_, _) => Drawn.DrawnWorkarounds.OnThemeChanged(this);
#endif
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
#if SCREEN_TOUR
		var shell = new AppShell();
		Diagnostics.ScreenTour.Start(shell);
		return new Window(shell);
#else
		return new Window(new AppShell());
#endif
	}
}