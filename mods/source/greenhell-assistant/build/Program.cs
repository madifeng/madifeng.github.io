using System;
using System.IO;
using System.Linq;
using Mono.Cecil;

// Unity's Mono runtime in the tested Windows build loads the framework types
// from mscorlib and System.Core. Match the type scopes of the 0.3.1 release.
if (args.Length != 3) throw new ArgumentException("Expected the GreenHellAssistant build output.");
var file = Path.GetFullPath(args[0]);
using var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
resolver.AddSearchDirectory(args[1]);
resolver.AddSearchDirectory(args[2]);
using var assembly = AssemblyDefinition.ReadAssembly(file, new ReaderParameters { InMemory = true, AssemblyResolver = resolver });
if (assembly.Name.Name != "GreenHellAssistant" || assembly.Name.HasPublicKey)
    throw new InvalidDataException("Unexpected build output.");
var module = assembly.MainModule;
var refs = module.AssemblyReferences;
var standard = refs.SingleOrDefault(r => r.Name == "netstandard");
if (standard == null) {
    if (!refs.Any(r => r.Name == "mscorlib") || !refs.Any(r => r.Name == "System.Core"))
        throw new InvalidDataException("Unexpected framework references.");
    return;
}
AssemblyNameReference Framework(string name) {
    var reference = AssemblyNameReference.Parse(name + ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
    refs.Add(reference);
    return reference;
}
var core = Framework("mscorlib");
var linq = Framework("System.Core");
foreach (var type in module.GetTypeReferences().Where(t => t.Scope == standard).ToArray()) {
    if (type.IsNested) continue; // Inherit the scope from the declaring type.
    type.Scope = type.Namespace == "System.Linq" || type.FullName == "System.Collections.Generic.HashSet`1" ? linq : core;
}
refs.Remove(standard);
using var buffer = new MemoryStream();
assembly.Write(buffer);
buffer.Position = 0;
using var check = AssemblyDefinition.ReadAssembly(buffer);
if (check.MainModule.AssemblyReferences.Any(r => r.Name == "netstandard"))
    throw new InvalidDataException("Mono framework conversion failed.");
File.WriteAllBytes(file, buffer.ToArray());
