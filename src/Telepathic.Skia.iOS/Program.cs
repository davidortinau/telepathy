using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform.Skia.iOS;

namespace Telepathic.Skia.iOS;

public class TelepathicSkiaApp : IosSkiaApplication
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

public static class Program
{
	public static void Main(string[] args)
	{
		Telepathic.Diagnostics.StartupTrace.Mark("Main");
		IosSkiaApplication.Run<TelepathicSkiaApp>(args);
	}
}
