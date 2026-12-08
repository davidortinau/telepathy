using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Telepathic.Diagnostics;

/// <summary>
/// Startup marks for benchmarking. Times are relative to the OS process start, so they include
/// the time before managed code runs. The calls compile away unless the app is built with
/// <c>-p:StartupTrace=true</c>. See docs/startup-benchmark.md.
/// </summary>
public static class StartupTrace
{
	static readonly List<(string Name, double Ms)> Marks = new();
	static bool _dumped;

	[Conditional("STARTUP_TRACE")]
	public static void Mark(string name)
	{
		var ms = ElapsedSinceProcessStartMs();
		lock (Marks)
			Marks.Add((name, ms));
	}

	/// <summary>Marks the first frame and writes all marks to the log.</summary>
	[Conditional("STARTUP_TRACE")]
	public static void Dump()
	{
		lock (Marks)
		{
			if (_dumped)
				return;
			_dumped = true;
		}
		Mark("first-frame");
		lock (Marks)
		{
			foreach (var (n, ms) in Marks)
				Write($"[trace] {ms,8:F0} ms  {n}");
			Write($"[bench] startup-ms {Marks[^1].Ms:F0}");
		}
	}

	static void Write(string line)
	{
#if ANDROID
		Android.Util.Log.Info("TelepathicBench", line);
#else
		Console.WriteLine(line);
#endif
	}

#if ANDROID
	static readonly double StartMs = GetProcessStartSinceBootMs();

	static double ElapsedSinceProcessStartMs() => Android.OS.SystemClock.ElapsedRealtime() - StartMs;

	// API 33+ gives the time of the launch request, which is correct when the process was pre-forked.
	static double GetProcessStartSinceBootMs() =>
		OperatingSystem.IsAndroidVersionAtLeast(33)
			? Android.OS.Process.StartRequestedElapsedRealtime
			: Android.OS.Process.StartElapsedRealtime;
#else
	static readonly double StartUnixMs = GetProcessStartUnixMs();

	static double ElapsedSinceProcessStartMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - StartUnixMs;

	[DllImport("libc")]
	static extern int sysctl(int[] name, uint namelen, byte[] oldp, ref nint oldlenp, nint newp, nint newlen);

	// CTL_KERN, KERN_PROC, KERN_PROC_PID: kinfo_proc starts with p_starttime (struct timeval).
	static double GetProcessStartUnixMs()
	{
		var buf = new byte[1024];
		nint len = buf.Length;
		if (sysctl(new[] { 1, 14, 1, Environment.ProcessId }, 4, buf, ref len, 0, 0) != 0)
			return double.NaN;
		var sec = BitConverter.ToInt64(buf, 0);
		var usec = BitConverter.ToInt32(buf, 8);
		return sec * 1000.0 + usec / 1000.0;
	}
#endif
}
