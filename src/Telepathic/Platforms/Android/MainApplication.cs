using Android.App;
using Android.Runtime;

namespace Telepathic;

[Application]
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
		Diagnostics.StartupTrace.Mark("MainApplication ctor");
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
