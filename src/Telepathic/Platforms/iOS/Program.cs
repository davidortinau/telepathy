using ObjCRuntime;
using UIKit;

namespace Telepathic;

public class Program
{
	// This is the main entry point of the application.
	static void Main(string[] args)
	{
		Diagnostics.StartupTrace.Mark("Main");
		// if you want to use a different Application Delegate class from "AppDelegate"
		// you can specify it here.
		UIApplication.Main(args, null, typeof(AppDelegate));
	}
}
