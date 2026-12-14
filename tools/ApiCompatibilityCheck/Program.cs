using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;

if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: ApiCompatibilityCheck <mod-dll> <game-data-dir> <ritsulib-dir>");
    return 2;
}

var modPath = Path.GetFullPath(args[0]);
var directories = new[] { Path.GetDirectoryName(modPath)!, args[1], args[2] };
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    foreach (var directory in directories)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(path))
        {
            return AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));
        }
    }
    return null;
};

var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(modPath);
var failures = new List<string>();
WorkshopCheck.Inspect(modPath, failures);
var checkedTargets = 0;
const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

void Check(MethodBase? original, Type patchType, IEnumerable<MethodInfo> patches, string label)
{
    if (original is null)
    {
        failures.Add($"Missing target: {label}");
        return;
    }
    checkedTargets++;
    foreach (var patch in patches)
    {
        foreach (var parameter in patch.GetParameters())
        {
            var name = parameter.Name!;
            Type? expected;
            if (name == "__instance")
            {
                expected = original.DeclaringType;
            }
            else if (name == "__result")
            {
                expected = (original as MethodInfo)?.ReturnType;
            }
            else if (name.StartsWith("___"))
            {
                expected = AccessTools.Field(original.DeclaringType, name[3..])?.FieldType;
            }
            else if (name.StartsWith("__") && int.TryParse(name[2..], out var index))
            {
                expected = original.GetParameters().ElementAtOrDefault(index)?.ParameterType;
            }
            else if (name.StartsWith("__"))
            {
                continue;
            }
            else
            {
                expected = original.GetParameters().FirstOrDefault(p => p.Name == name)?.ParameterType;
            }

            var actual = parameter.ParameterType;
            if (actual.IsByRef) actual = actual.GetElementType()!;
            if (expected?.IsByRef == true) expected = expected.GetElementType();
            if (expected is null || (!actual.IsAssignableFrom(expected)
                && !actual.ContainsGenericParameters && !expected.ContainsGenericParameters))
            {
                failures.Add($"Invalid injection: {patchType.Name}.{patch.Name}({name}: {actual}) -> {label} ({expected})");
            }
        }
    }
    Console.WriteLine($"OK {patchType.Name} -> {original.DeclaringType?.Name}.{original.Name}");
}

foreach (var type in assembly.GetTypes().Where(t => t.Namespace == "GuZhenRen.Patches"))
{
    try
    {
        var targetFactory = type.GetMethod("GetTargets", flags);
        if (targetFactory is not null)
        {
            var patches = type.GetMethods(flags)
                .Where(m => m.Name is "Prefix" or "Postfix" or "Finalizer").ToArray();
            foreach (var target in (Array)targetFactory.Invoke(null, null)!)
            {
                var targetType = target!.GetType();
                T Read<T>(string name) => (T)targetType.GetProperty(name)!.GetValue(target)!;
                var owner = Read<Type>("TargetType");
                var name = Read<string>("MethodName");
                var parameters = Read<Type[]?>("ParameterTypes");
                var kind = Read<MethodType>("HarmonyMethodType");
                MethodBase? original = kind switch
                {
                    MethodType.Constructor => AccessTools.Constructor(owner, parameters),
                    MethodType.Getter => AccessTools.PropertyGetter(owner, name),
                    MethodType.Setter => AccessTools.PropertySetter(owner, name),
                    MethodType.Normal => AccessTools.Method(owner, name, parameters),
                    _ => throw new NotSupportedException($"Unsupported method type {kind}")
                };
                Check(original, type, patches, target.ToString()!);
            }
        }

        foreach (var method in type.GetMethods(flags))
        {
            var attributes = method.GetCustomAttributes<HarmonyPatch>().ToArray();
            var info = attributes.SingleOrDefault()?.info
                ?? type.GetCustomAttributes<HarmonyPatch>().SingleOrDefault()?.info;
            if (info?.declaringType is null || info.methodName is null
                || !method.GetCustomAttributes().Any(a =>
                    a is HarmonyPrefix or HarmonyPostfix or HarmonyFinalizer or HarmonyTranspiler))
            {
                continue;
            }
            Check(AccessTools.Method(info.declaringType, info.methodName, info.argumentTypes),
                type, [method], $"{info.declaringType?.Name}.{info.methodName}");
        }

        // Static reflection handles can silently stop working after API changes.
        foreach (var field in type.GetFields(flags).Where(f => typeof(MemberInfo).IsAssignableFrom(f.FieldType)))
        {
            if (field.GetValue(null) is null)
            {
                failures.Add($"Missing reflection handle: {type.Name}.{field.Name}");
            }
        }
    }
    catch (Exception ex)
    {
        failures.Add($"{type.Name}: {ex.GetBaseException().Message}");
    }
}

var runtime = Assembly.Load("STS2-RitsuLib.Runtime");
var registry = runtime.GetType("STS2RitsuLib.RunData.RunSavedDataRegistry");
var store = runtime.GetType("STS2RitsuLib.RunData.RunSavedDataStore");
if (store?.Assembly != registry?.Assembly || registry is null)
{
    failures.Add("ChunQiuChan registry and store no longer share an assembly.");
}
foreach (var name in new[] { "BuildPayloadFromSerializable", "AttachDocumentFromJson" })
{
    if (registry?.GetMethod(name, flags) is null)
    {
        failures.Add($"Missing ChunQiuChan save bridge: {name}");
    }
}

foreach (var failure in failures) Console.Error.WriteLine("FAIL " + failure);
Console.WriteLine($"Checked {checkedTargets} patch targets; {failures.Count} failure(s).");
return failures.Count == 0 ? 0 : 1;
