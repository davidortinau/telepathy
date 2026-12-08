using Android.App;
using Android.Runtime;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform.Skia.Android;

namespace Telepathic;

[Activity(Label = "Telepathic Skia", MainLauncher = true, Exported = true,
	Theme = "@android:style/Theme.DeviceDefault.NoActionBar", ConfigurationChanges = HandledConfigurationChanges)]
public class MainActivity : SkiaActivity
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

// The Skia host does not need an Application class. This one gives the startup trace the same first mark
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
