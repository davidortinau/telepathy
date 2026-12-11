using Microsoft.Maui.Hosting;

namespace Telepathic.Drawn;

public class TelepathicDrawnApp : BackendIosApplication
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

public static class Program
{
	public static void Main(string[] args)
	{
		Telepathic.Diagnostics.StartupTrace.Mark("Main");
		BackendIosApplication.Run<TelepathicDrawnApp>(args);
	}
}
