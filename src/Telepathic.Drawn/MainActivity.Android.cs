using Android.App;
using Android.Runtime;
using Microsoft.Maui.Hosting;

namespace Telepathic;

// The label of the activity is the label of the app (ApplicationTitle of the head).
[Activity(MainLauncher = true, Exported = true,
	Theme = "@style/Maui.SplashTheme", ConfigurationChanges = HandledConfigurationChanges)]
public class MainActivity : BackendActivity
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

// The drawn hosts do not need an Application class. This one gives the startup trace the same first mark
// as the native head (first managed code).
[global::Android.App.Application]
public class MainApplication : global::Android.App.Application
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
		Diagnostics.StartupTrace.Mark("MainApplication ctor");
	}
}
