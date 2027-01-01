// Copies the game's code under other names, so the Unity editor can use it next to its own: Patch.exe <Managed folder> <target folder>
// Only the copy in bin is changed. Nothing in it talks to Steam. After CS1_CityCheck.
using System;
using System.Collections.Generic;
using System.IO;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class Patch
{
    // Unity calls the scripts of every project Assembly-CSharp, and the test's own scripts need that name.
    static readonly Dictionary<string, string> Names = new Dictionary<string, string> { { "Assembly-CSharp", "CitiesGame" }, { "Assembly-CSharp-firstpass", "CitiesGame-firstpass" } };
    /// <summary>Parts of the game that are only opened and closed. Nothing in them runs, because it needs a whole city.</summary>
    static readonly string[] Empty = { "PoliciesPanel", "EconomyPanel", "UnlockingPanel", "EconomyWrapper" };

    static int Main(string[] a)
    {
        DefaultAssemblyResolver found = new DefaultAssemblyResolver();
        found.AddSearchDirectory(a[0]);
        AssemblyDefinition shared = AssemblyDefinition.ReadAssembly(Path.Combine(a[0], "ColossalManaged.dll"), new ReaderParameters { AssemblyResolver = found });
        foreach (TypeDefinition t in shared.MainModule.GetTypes())
            if (t.Namespace == "ColossalFramework.PlatformServices") foreach (MethodDefinition m in t.Methods) if (m.IsInternalCall) { m.IsInternalCall = false; m.IsIL = m.IsManaged = true; Body(m, null); }
        shared.Write(Path.Combine(a[1], "ColossalManaged.dll"));
        foreach (KeyValuePair<string, string> name in Names)
        {
            AssemblyDefinition d = AssemblyDefinition.ReadAssembly(Path.Combine(a[0], name.Key + ".dll"), new ReaderParameters { AssemblyResolver = found });
            d.Name.Name = name.Value;
            d.MainModule.Name = name.Value + ".dll";
            foreach (AssemblyNameReference r in d.MainModule.AssemblyReferences) if (Names.ContainsKey(r.Name)) r.Name = Names[r.Name];
            if (name.Key == "Assembly-CSharp")
            {
                foreach (string type in Empty) foreach (MethodDefinition m in d.MainModule.GetType(type).Methods) if (m.HasBody && !m.IsConstructor) Body(m, null);
                // Every expansion is there.
                foreach (MethodDefinition m in d.MainModule.GetType("SteamHelper").Methods) if (m.Name == "IsDLCOwned") Body(m, delegate(ILProcessor il) { il.Emit(OpCodes.Ldc_I4_1); });
            }
            d.Write(Path.Combine(a[1], name.Value + ".dll"));
        }
        return 0;
    }

    /// <summary>A new body that returns what is put on the stack, or nothing.</summary>
    static void Body(MethodDefinition m, Action<ILProcessor> value)
    {
        m.Body = new MethodBody(m);
        ILProcessor il = m.Body.GetILProcessor();
        if (value != null) value(il);
        else if (m.ReturnType.FullName != "System.Void")
        {
            m.Body.InitLocals = true;
            m.Body.Variables.Add(new VariableDefinition(m.ReturnType));
            il.Emit(OpCodes.Ldloc_0);
        }
        il.Emit(OpCodes.Ret);
    }
}
