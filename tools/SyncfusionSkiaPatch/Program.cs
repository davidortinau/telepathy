using Mono.Cecil;
using Mono.Cecil.Cil;

// usage: SyncfusionSkiaPatch <input Syncfusion.Maui.Toolkit.dll> <output dll> [<file with one path of a reference assembly on each line>]
//
// The portable build of Syncfusion.Maui.Toolkit has these stubs, which throw NotImplementedException:
//   Graphics.Internals.TextMeasurer.CreateTextMeasurer()
//   Graphics.Internals.CanvasExtensions.DrawText(ICanvas, string, float, float, ITextElement)
//   Graphics.Internals.CanvasExtensions.DrawText(ICanvas, string, Rect, HorizontalAlignment, VerticalAlignment, ITextElement)
// This tool replaces each body with a call of the method of the same shape in
// Telepathic.Skia.SyncfusionHooks.PortableHooks. Nothing else in the assembly changes.

if (args.Length is < 2 or > 3)
{
	Console.Error.WriteLine("usage: SyncfusionSkiaPatch <input dll> <output dll> [<file with reference assembly paths>]");
	return 2;
}

const string HooksAssembly = "Telepathic.Skia.SyncfusionHooks";
const string HooksNamespace = "Telepathic.Skia.SyncfusionHooks";
const string HooksType = "PortableHooks";
const string Internals = "Syncfusion.Maui.Toolkit.Graphics.Internals";

// To write the assembly, Cecil must find the types of constants (default values of parameters) in other assemblies.
var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0]))!);
resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location)!);
if (args.Length == 3)
	foreach (var directory in File.ReadAllLines(args[2]).Where(line => line.Length > 0).Select(line => Path.GetDirectoryName(Path.GetFullPath(line))!).Distinct())
		resolver.AddSearchDirectory(directory);

using var assembly = AssemblyDefinition.ReadAssembly(args[0], new ReaderParameters { ReadingMode = ReadingMode.Immediate, InMemory = true, AssemblyResolver = resolver });
var module = assembly.MainModule;

var hooksReference = module.AssemblyReferences.FirstOrDefault(r => r.Name == HooksAssembly);
if (hooksReference is null)
{
	hooksReference = new AssemblyNameReference(HooksAssembly, new Version(1, 0, 0, 0));
	module.AssemblyReferences.Add(hooksReference);
}
var hooks = new TypeReference(HooksNamespace, HooksType, module, hooksReference);

var patched = 0;
patched += Redirect($"{Internals}.TextMeasurer", "CreateTextMeasurer", 0, "CreateTextMeasurer");
patched += Redirect($"{Internals}.CanvasExtensions", "DrawText", 5, "DrawText");
patched += Redirect($"{Internals}.CanvasExtensions", "DrawText", 6, "DrawText");
if (patched != 3)
{
	Console.Error.WriteLine($"SyncfusionSkiaPatch: expected 3 stubs in {args[0]}, found {patched}. The Syncfusion version is different: examine the stubs again.");
	return 1;
}

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
assembly.Write(args[1]);
Console.WriteLine($"SyncfusionSkiaPatch: {patched} stubs -> {HooksAssembly} in {args[1]}");
return 0;

int Redirect(string typeName, string methodName, int parameterCount, string hookName)
{
	var type = module.GetType(typeName);
	var method = type?.Methods.SingleOrDefault(m => m.Name == methodName && m.IsStatic && m.Parameters.Count == parameterCount);
	if (method is null || !method.HasBody)
		return 0;

	// Only a stub is replaced: a body that makes a NotImplementedException and throws it.
	var isStub = method.Body.Instructions.Any(i => i.OpCode == OpCodes.Newobj && i.Operand is MethodReference { DeclaringType.Name: "NotImplementedException" })
		&& method.Body.Instructions.Count <= 4;
	if (!isStub)
		return 0;

	var hook = new MethodReference(hookName, method.ReturnType, hooks) { HasThis = false };
	foreach (var parameter in method.Parameters)
		hook.Parameters.Add(new ParameterDefinition(parameter.ParameterType));

	var body = method.Body;
	body.Instructions.Clear();
	body.ExceptionHandlers.Clear();
	body.Variables.Clear();
	var il = body.GetILProcessor();
	foreach (var parameter in method.Parameters)
		il.Emit(OpCodes.Ldarg, parameter);
	il.Emit(OpCodes.Call, hook);
	il.Emit(OpCodes.Ret);
	return 1;
}
