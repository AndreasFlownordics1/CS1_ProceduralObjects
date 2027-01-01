// Makes a copy of a file where native code does nothing: Quiet.exe <UnityEngine.dll> <copy>
// That code is only inside the running game, and the tests do without it. In the copy of Unity it asks the test instead, through the class
// UnityEngine.Quiet: a list with the name of what was called, the object it was called on, and what it was given. Null means that there is
// no answer, and then it does nothing. Other files, such as the game's own library, get no class, and native code does nothing in them.
using System;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class Quiet
{
    static int Main(string[] a)
    {
        AssemblyDefinition d = AssemblyDefinition.ReadAssembly(a[0]);
        ModuleDefinition m = d.MainModule;
        FieldReference answer = null;
        MethodReference ask = null;
        if (d.Name.Name == "UnityEngine")
        {
            GenericInstanceType converter = new GenericInstanceType(new TypeReference("System", "Converter`2", m, m.TypeSystem.CoreLibrary));
            converter.GenericArguments.Add(new ArrayType(m.TypeSystem.Object));
            converter.GenericArguments.Add(m.TypeSystem.Object);
            GenericParameter from = new GenericParameter(converter.ElementType), to = new GenericParameter(converter.ElementType);
            converter.ElementType.GenericParameters.Add(from);
            converter.ElementType.GenericParameters.Add(to);
            ask = new MethodReference("Invoke", to, converter) { HasThis = true };
            ask.Parameters.Add(new ParameterDefinition(from));
            TypeDefinition t = new TypeDefinition("UnityEngine", "Quiet", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, m.TypeSystem.Object);
            FieldDefinition f = new FieldDefinition("Answer", FieldAttributes.Public | FieldAttributes.Static, converter);
            t.Fields.Add(f);
            m.Types.Add(t);
            answer = f;
        }
        // The quick way to ask for a component wants an address to put it in. The slow way finds the same.
        if (answer != null)
            foreach (string of in new string[] { "UnityEngine.GameObject", "UnityEngine.Component" })
                foreach (MethodDefinition n in m.GetType(of).Methods)
                    if (n.Name == "GetComponent" && n.HasGenericParameters) Slow(m, n);
        int count = 0;
        foreach (TypeDefinition t in new List<TypeDefinition>(m.GetTypes()))
            foreach (MethodDefinition n in t.Methods)
            {
                if (!n.IsInternalCall && !n.IsPInvokeImpl) continue;
                if (n.IsPInvokeImpl) n.PInvokeInfo = null;
                n.IsInternalCall = n.IsPInvokeImpl = false;
                n.IsIL = n.IsManaged = true;
                Fill(m, n, answer, ask);
                count++;
            }
        d.Write(a[1]);
        Console.WriteLine(count + " native methods of " + d.Name.Name + " do nothing by themselves.");
        return 0;
    }

    static void Slow(ModuleDefinition m, MethodDefinition n)
    {
        MethodReference type = null, get = null;
        foreach (MemberReference r in m.GetMemberReferences()) if (r.FullName.Contains("System.Type::GetTypeFromHandle(")) type = (MethodReference)r;
        foreach (MethodDefinition other in n.DeclaringType.Methods) if (other.Name == n.Name && other.Parameters.Count == 1 && other.Parameters[0].ParameterType.Name == "Type") get = other;
        n.Body = new MethodBody(n);
        ILProcessor il = n.Body.GetILProcessor();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldtoken, n.GenericParameters[0]);
        il.Emit(OpCodes.Call, type);
        il.Emit(OpCodes.Call, get);
        il.Emit(OpCodes.Unbox_Any, n.GenericParameters[0]);
        il.Emit(OpCodes.Ret);
    }

    static void Fill(ModuleDefinition m, MethodDefinition n, FieldReference answer, MethodReference ask)
    {
        n.Body = new MethodBody(n);
        n.Body.InitLocals = true;
        ILProcessor il = n.Body.GetILProcessor();
        bool nothing = n.ReturnType.FullName == "System.Void";
        VariableDefinition empty = nothing ? null : new VariableDefinition(n.ReturnType);
        if (!nothing) n.Body.Variables.Add(empty);
        Instruction end = il.Create(OpCodes.Nop);
        if (answer != null && !n.ReturnType.IsPointer)
        {
            VariableDefinition with = new VariableDefinition(new ArrayType(m.TypeSystem.Object)), result = new VariableDefinition(m.TypeSystem.Object);
            n.Body.Variables.Add(with);
            n.Body.Variables.Add(result);
            il.Emit(OpCodes.Ldsfld, answer);
            il.Emit(OpCodes.Brfalse, end);
            il.Emit(OpCodes.Ldc_I4, n.Parameters.Count + 2);
            il.Emit(OpCodes.Newarr, m.TypeSystem.Object);
            il.Emit(OpCodes.Stloc, with);
            il.Emit(OpCodes.Ldloc, with);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldstr, n.DeclaringType.Name + "." + n.Name);
            il.Emit(OpCodes.Stelem_Ref);
            if (n.HasThis && !n.DeclaringType.IsValueType)
            {
                il.Emit(OpCodes.Ldloc, with);
                il.Emit(OpCodes.Ldc_I4_1);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Stelem_Ref);
            }
            foreach (ParameterDefinition p in n.Parameters)
            {
                TypeReference t = p.ParameterType;
                ByReferenceType there = t as ByReferenceType;
                if (there != null) t = there.ElementType;
                if (t.IsPointer) continue;
                il.Emit(OpCodes.Ldloc, with);
                il.Emit(OpCodes.Ldc_I4, p.Index + 2);
                il.Emit(OpCodes.Ldarg, p);
                if (there != null) il.Emit(OpCodes.Ldobj, t);
                il.Emit(OpCodes.Box, t);
                il.Emit(OpCodes.Stelem_Ref);
            }
            il.Emit(OpCodes.Ldsfld, answer);
            il.Emit(OpCodes.Ldloc, with);
            il.Emit(OpCodes.Callvirt, ask);
            il.Emit(OpCodes.Stloc, result);
            // What was given by reference may have another value now.
            foreach (ParameterDefinition p in n.Parameters)
            {
                ByReferenceType there = p.ParameterType as ByReferenceType;
                if (there == null || there.ElementType.IsPointer) continue;
                il.Emit(OpCodes.Ldarg, p);
                il.Emit(OpCodes.Ldloc, with);
                il.Emit(OpCodes.Ldc_I4, p.Index + 2);
                il.Emit(OpCodes.Ldelem_Ref);
                il.Emit(OpCodes.Unbox_Any, there.ElementType);
                il.Emit(OpCodes.Stobj, there.ElementType);
            }
            if (!nothing)
            {
                il.Emit(OpCodes.Ldloc, result);
                il.Emit(OpCodes.Brfalse, end);
                il.Emit(OpCodes.Ldloc, result);
                il.Emit(OpCodes.Unbox_Any, n.ReturnType);
                il.Emit(OpCodes.Ret);
            }
        }
        il.Append(end);
        if (!nothing) il.Emit(OpCodes.Ldloc, empty);
        il.Emit(OpCodes.Ret);
    }
}
