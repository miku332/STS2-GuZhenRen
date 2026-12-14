using Mono.Cecil;

// Offline preflight for our managed payload only. Steam applies its own review.
internal static class WorkshopCheck
{
    internal static void Inspect(string path, List<string> failures)
    {
        using var module = ModuleDefinition.ReadModule(path);
        if (!module.Attributes.HasFlag(ModuleAttributes.ILOnly))
            failures.Add("Expected a managed IL-only mod");
        foreach (var method in module.GetTypes().SelectMany(t => t.Methods))
        {
            if (method.IsPInvokeImpl || method.CustomAttributes.Any(a =>
                    a.AttributeType.Name is "UnmanagedCallersOnlyAttribute" or "LibraryImportAttribute"))
                failures.Add("Native interop: " + method.FullName);
        }

        var calls = module.GetMemberReferences().OfType<MethodReference>().ToArray();
        foreach (var call in calls)
        {
            var type = call.DeclaringType.FullName;
            if (type is "System.Runtime.InteropServices.NativeLibrary" or "System.Diagnostics.Process"
                or "System.Diagnostics.ProcessStartInfo" or "System.IO.File" or "System.IO.Directory"
                or "System.IO.FileStream" or "System.IO.FileInfo" or "System.IO.DirectoryInfo"
                or "Godot.FileAccess" or "Godot.DirAccess" or "Godot.GDExtensionManager"
                || type.StartsWith("System.Reflection.Emit.", StringComparison.Ordinal)
                || (type is "System.Reflection.Assembly" or "System.Runtime.Loader.AssemblyLoadContext"
                    && call.Name.StartsWith("Load", StringComparison.Ordinal))
                || (type == "Godot.OS" && call.Name is "ShellOpen" or "CreateProcess" or "Kill" or "Execute" or "ExecuteWithPipe")
                || (type == "Godot.ProjectSettings" && call.Name == "LoadResourcePack"))
                failures.Add("Workshop review required: " + call.FullName);
        }
        foreach (var member in new[] { "ModStorage.For", "ModStorage.WriteText", "ModStorage.ReadText",
                     "ModHelper.GetLoadedMods", "ModHelper.OpenLink" })
            if (!calls.Any(c => c.DeclaringType.Namespace == "MegaCrit.Sts2.Core.Modding"
                && c.DeclaringType.Name + "." + c.Name == member))
                failures.Add("Missing official API: " + member);

        foreach (var name in new[] { "Act4LobbyBinding", "DraggableAct4Panel", "MaxHpLossOverlay" })
            if (!module.GetTypes().Any(t => t.Name == name && t.Methods.Any(m => m.Name == "InvokeGodotClassMethod")))
                failures.Add("Missing generated Godot script bindings: " + name);
        Console.WriteLine($"Inspected {calls.Length} managed method references.");
    }
}
