using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class PatchEngine
{
    static IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> roots)
    {
        foreach (var t in roots)
        {
            yield return t;
            foreach (var c in Types(t.NestedTypes))
                yield return c;
        }
    }

    static Dictionary<string, object> Obj(object x)
    {
        return (Dictionary<string, object>)x;
    }

    static object[] Arr(object x)
    {
        return (object[])x;
    }

    static int Num(object x)
    {
        return Convert.ToInt32(x);
    }

    static string Str(object x)
    {
        return Convert.ToString(x);
    }

    static bool Has(Dictionary<string, object> x, string key)
    {
        return x.ContainsKey(key);
    }

    static Instruction At(List<Instruction> code, object i)
    {
        int n = Num(i);
        return n < 0 ? null : code[n];
    }

    public static int Apply(string original, string helper, string output, string managed, byte[] recipe)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(managed);
        resolver.AddSearchDirectory(Path.GetDirectoryName(helper));
        using (var m = ModuleDefinition.ReadModule(original, new ReaderParameters { AssemblyResolver = resolver }))
        using (var h = ModuleDefinition.ReadModule(helper))
        {
            var methods = new Dictionary<string, MethodReference>();
            var fields = new Dictionary<string, FieldReference>();
            var types = new Dictionary<string, TypeReference>();
            foreach (var t in Types(m.Types))
            {
                types[t.FullName] = t;
                foreach (var f in t.Fields)
                    fields[f.FullName] = f;
                foreach (var method in t.Methods)
                {
                    methods[method.FullName] = method;
                    if (!method.HasBody)
                        continue;
                    foreach (var i in method.Body.Instructions)
                    {
                        var mr = i.Operand as MethodReference;
                        var fr = i.Operand as FieldReference;
                        var tr = i.Operand as TypeReference;
                        if (mr != null && !methods.ContainsKey(mr.FullName))
                            methods[mr.FullName] = mr;
                        if (fr != null && !fields.ContainsKey(fr.FullName))
                            fields[fr.FullName] = fr;
                        if (tr != null)
                            types[tr.FullName] = tr;
                    }
                }
            }

            var hm = new Dictionary<string, MethodDefinition>();
            foreach (var t in Types(h.Types))
                foreach (var method in t.Methods)
                    hm[method.FullName] = method;
            types["System.Int32"] = m.TypeSystem.Int32;
            var ops = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)).ToDictionary(x => x.Name);
            var serial = new JavaScriptSerializer
            {
                MaxJsonLength = 2000000
            };
            var entries = Arr(serial.DeserializeObject(System.Text.Encoding.UTF8.GetString(recipe).TrimStart('\uFEFF')));
            if (entries.Length != 34)
                throw new InvalidDataException("Unexpected patch recipe.");
            foreach (var item in entries)
            {
                var r = Obj(item);
                string name = Str(r["method"]);
                MethodDefinition met;
                if (Has(r, "new"))
                {
                    if (name != "System.Void Inputs::OnGUI()" || methods.ContainsKey(name))
                        throw new InvalidDataException("Unexpected new method.");
                    met = new MethodDefinition("OnGUI", Mono.Cecil.MethodAttributes.Private | Mono.Cecil.MethodAttributes.HideBySig, m.TypeSystem.Void);
                    m.GetType("Inputs").Methods.Add(met);
                }
                else
                {
                    met = methods[name] as MethodDefinition;
                    if (met == null || !met.HasBody || met.Body.Instructions.Count != Num(r["oldCount"]))
                        throw new InvalidDataException("Unsupported hook: " + name);
                }

                var body = met.Body;
                var old = body.Instructions.ToArray();
                var handlers = body.ExceptionHandlers.ToArray();
                if (Has(r, "vars"))
                {
                    body.Variables.Clear();
                    foreach (var ty in Arr(r["vars"]))
                        body.Variables.Add(new VariableDefinition(types[Str(ty)]));
                }

                var list = new List<Instruction>();
                var targets = new Dictionary<int, object>();
                foreach (var token in Arr(r["code"]))
                {
                    var e = Obj(token);
                    if (Has(e, "copy"))
                    {
                        int first = Num(e["copy"]), n = Has(e, "count") ? Num(e["count"]) : 1;
                        for (int i = 0; i < n; i++)
                            list.Add(old[first + i]);
                        if (Has(e, "target"))
                            targets[list.Count - 1] = e["target"];
                        continue;
                    }

                    var ip = Instruction.Create(OpCodes.Nop);
                    ip.OpCode = ops[Str(e["op"])];
                    var v = e["v"];
                    switch (Str(e["k"]))
                    {
                        case "None":
                            break;
                        case "Instruction":
                        case "Instruction[]":
                            targets[list.Count] = v;
                            break;
                        case "VariableDefinition":
                            ip.Operand = body.Variables[Num(v)];
                            break;
                        case "ParameterDefinition":
                            ip.Operand = met.Parameters[Num(v)];
                            break;
                        case "SByte":
                            ip.Operand = Convert.ToSByte(v);
                            break;
                        case "String":
                            ip.Operand = Str(v);
                            break;
                        case "MethodReference":
                        case "MethodDefinition":
                            string key = Str(v);
                            ip.Operand = hm.ContainsKey(key) ? m.ImportReference(hm[key]) : methods[key];
                            break;
                        case "FieldReference":
                        case "FieldDefinition":
                            ip.Operand = fields[Str(v)];
                            break;
                        default:
                            throw new InvalidDataException("Unexpected operand type.");
                    }

                    list.Add(ip);
                }

                foreach (var target in targets)
                {
                    object[] many = target.Value as object[];
                    list[target.Key].Operand = many == null ? (object)At(list, target.Value) : many.Select(i => At(list, i)).ToArray();
                }

                body.Instructions.Clear();
                foreach (var ip in list)
                    body.Instructions.Add(ip);
                body.ExceptionHandlers.Clear();
                int index = 0;
                foreach (var token in Arr(r["eh"]))
                {
                    var e = Obj(token);
                    var eh = handlers[index++];
                    if (eh.HandlerType.ToString() != Str(e["type"]))
                        throw new InvalidDataException("Exception handler mismatch.");
                    eh.TryStart = At(list, e["TryStart"]);
                    eh.TryEnd = At(list, e["TryEnd"]);
                    eh.HandlerStart = At(list, e["HandlerStart"]);
                    eh.HandlerEnd = At(list, e["HandlerEnd"]);
                    eh.FilterStart = At(list, e["FilterStart"]);
                    body.ExceptionHandlers.Add(eh);
                }

                body.InitLocals = Convert.ToBoolean(r["init"]);
                body.MaxStackSize = Num(r["max"]);
            }

            m.Write(output);
            using (var check = ModuleDefinition.ReadModule(output))
            {
                if (check.GetType("Inputs").Methods.Count(x => x.Name == "OnGUI") != 1)
                    throw new InvalidDataException("Patch verification failed.");
                var method = check.GetType("Map").Methods.Single(x => x.Name == "CreateMapFromGameData");
                if (!method.Body.Instructions.Any(x => x.Operand != null && x.Operand.ToString().Contains("Geography::NoteScenario")))
                    throw new InvalidDataException("Geography hook missing.");
            }

            return entries.Length;
        }
    }
}
