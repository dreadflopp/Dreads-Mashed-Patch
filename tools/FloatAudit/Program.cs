using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Mutagen.Bethesda.Skyrim;
using Noggog;

// Run from repository root after refreshing RecordHandlerCoverage.
var asm = typeof(ICellGetter).Assembly;
var mapping = File.ReadLines("docs/record-code-interface-mapping.md").Where(l => l.StartsWith("| "))
    .Select(l => l.Split('|').Select(s => s.Trim(' ', '`')).ToArray()).Where(a => a.Length > 5).ToArray();
var tes = File.ReadAllLines(args[0]);
// The migration script passes a scratch directory with freshly generated coverage.
var directory = args.Length > 1 ? args[1] : "docs";
var reports = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "record-handler-coverage.json")));
var types = asm.GetTypes().Where(t => t.IsInterface && t.Name.EndsWith("Getter")).ToArray();
IEnumerable<System.Reflection.PropertyInfo> Props(Type t) =>
    t.GetInterfaces().Prepend(t).SelectMany(x => x.GetProperties()).Where(p => p.GetIndexParameters().Length == 0).DistinctBy(p => p.Name);

IEnumerable<string> Walk(Type t, HashSet<Type> path)
{
    if (t == typeof(float) || t == typeof(double) || t == typeof(Half) || t == typeof(Percent) || Regex.IsMatch(t.Name, @"^P\d(Float|Double)$"))
    {
        yield return ":" + t.Name;
        yield break;
    }
    if (path.Count > 10 || path.Contains(t) || t.Name.Contains("FormLink") || t.IsEnum || t.IsPrimitive) yield break;
    HashSet<Type> next = [.. path, t];
    if (t.IsArray || t.IsGenericType)
    {
        foreach (var arg in t.IsArray ? new[] { t.GetElementType()! } : t.GetGenericArguments())
            foreach (var s in Walk(arg, next)) yield return (Nullable.GetUnderlyingType(t) != null ? "?" : "[]") + s;
        yield break;
    }
    if (t.Assembly != asm || !t.IsInterface || typeof(ISkyrimMajorRecordGetter).IsAssignableFrom(t)) yield break;
    foreach (var p in Props(t))
        foreach (var s in Walk(p.PropertyType, next)) yield return "." + p.Name + s;
    if (path.Count < 10 && t.Name is "IConditionGetter" or "IVirtualMachineAdapterGetter" or "IScriptPropertyGetter" or "IAPerkEffectGetter" or "IAPackageDataGetter" or "ISceneActionGetter")
        foreach (var sub in types.Where(x => x != t && t.IsAssignableFrom(x)))
            foreach (var s in Walk(sub, next)) yield return "<" + sub.Name + ">" + s;
}
string Clean(string s) => Regex.Replace(s, "[^a-zA-Z0-9]", "").ToLowerInvariant();
var labels = new Dictionary<(string, string), List<int>>();
string record = "";
for (int n = 0; n < tes.Length; n++)
{
    var m = Regex.Match(tes[n], @"(?:wb(?:Ref)?Record|ReferenceRecord)\((\w{4}),");
    if (m.Success) record = m.Groups[1].Value;
    var f = Regex.Match(tes[n], @"wbFloat(?:Angle)?\((?:\w{4}, )?'([^']+)'");
    if (!f.Success) continue;
    var k = (record, Clean(f.Groups[1].Value));
    if (!labels.ContainsKey(k)) labels[k] = [];
    labels[k].Add(n + 1);
}
using var output = new StreamWriter(Path.Combine(directory, "float-fields.tsv"));
output.WriteLine("Record\tGetter\tTES5 record line (f)\tProperty\tRegistration:line\tPaths\tTES5 float label candidates (f)");
foreach (var report in reports.RootElement.EnumerateArray())
{
    var name = report.GetProperty("Getter").GetString();
    var getter = asm.GetType("Mutagen.Bethesda.Skyrim." + name, true)!;
    var code = mapping.FirstOrDefault(a => a[3] == name)?[1] ?? "-";
    if (code == "-") code = name!.StartsWith("IGlobal") ? "GLOB" : name == "IGameSettingFloatGetter" ? "GMST" : "-";
    var line = Array.FindIndex(tes, l => Regex.IsMatch(l, @"(wb(Ref)?Record|ReferenceRecord)\(" + code + ",")) + 1;
    var props = Props(getter).ToDictionary(p => p.Name);
    foreach (var p in report.GetProperty("Properties").EnumerateArray())
    {
        var key = p.GetProperty("Name").GetString()!;
        var paths = Walk(props[key].PropertyType, []).Distinct().Order(StringComparer.Ordinal).ToArray();
        if (paths.Length == 0) continue;
        var keys = p.GetProperty("HandlerKeys").EnumerateArray().Select(x => x.GetString()).ToArray();
        var regs = report.GetProperty("Registrations").EnumerateArray().Where(x => keys.Contains(x.GetProperty("Key").GetString()) ||
                (code == "INFO" && key == "Flags" && x.GetProperty("Key").GetString() == "ResetHours"))
            .Select(x => x.GetProperty("HandlerType") + ":" + x.GetProperty("SourceLine"));
        var matches = paths.Select(s => s.Split(':')[0].Split('.').Last().TrimEnd('?', '[', ']'))
            .Append(key).SelectMany(label => labels.GetValueOrDefault((code, Clean(label))) ?? []).Distinct().Order();
        output.WriteLine($"{code}\t{name}\t{line}\t{key}\t{string.Join(",", regs.DefaultIfEmpty(p.GetProperty("Status").ToString()))}\t{string.Join(",", paths)}\t{string.Join(",", matches.DefaultIfEmpty(0))}");
    }
}
Console.WriteLine($"Midpoint .NET {Math.Round((double)0.0546875f, 6):F6}, vector close {new P3Float(0, 0, 0).Equals(new P3Float(1e-10f, 0, 0))}");
Console.WriteLine($"Noggog boundary {0f.EqualsWithin(.000001f, .000001f)}, NaN {float.NaN.EqualsWithin(float.NaN)}, inf {float.PositiveInfinity.EqualsWithin(float.PositiveInfinity)}");
// Check the model against production comparers on the observed Skyrim bits and Wyrmstooth pair.
var lighting = new DreadsMashedPatch.PropertyHandlers.ByRecord.Cell.LightingHandler();
foreach (var bits in new[] { 14, 99, 1891 })
{
    var a = new CellLighting { LightFadeBegin = BitConverter.Int32BitsToSingle(bits) };
    var b = new CellLighting();
    Console.WriteLine($"XCLL {bits:X8} handler {lighting.AreValuesEqual(a, b)}, generated {CellLightingMixIn.Equals(a, b)}");
}
Console.WriteLine($"ACHR 4FDEE8 DMP rotations equal {DreadsMashedPatch.Comparisons.P3FloatComparison.RotationsEqual(new P3Float(0, -0f, 6.176385879516602f), new P3Float(0, 0, 6.176386833190918f))}");
var volume = new DreadsMashedPatch.RecordHandlers.ByRecord.SoundCategoryRecordHandler().PropertyHandlers["StaticVolumeMultiplier"];
Console.WriteLine($"SNCT 0172A1 DMP equal {volume.AreValuesEqual(58981f / 65535f, 58982f / 65535f)}");
var trees = Directory.GetFiles("DreadsMashedPatch", "*.cs", SearchOption.AllDirectories)
    .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(d => d is "obj" or "bin")).Order(StringComparer.Ordinal)
    .Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), path: f)).ToArray();
var refs = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!.ToString()!.Split(Path.PathSeparator)
    .Where(f => !f.Contains("DreadsMashedPatch.Core")).Select(f => MetadataReference.CreateFromFile(f));
var compilation = CSharpCompilation.Create("Review", trees.Append(CSharpSyntaxTree.ParseText("global using System; global using System.IO; global using System.Linq; global using System.Collections.Generic; global using System.Threading; global using System.Threading.Tasks; global using System.Net.Http;")), refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
// Roslyn here omits the SDK regex source generator. Ignore only its known missing method.
var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && !(d.Id == "CS8795" && d.GetMessage().Contains("WordBoundaryRegex"))).ToArray();
Console.WriteLine($"{trees.Length} files, {errors.Length} errors");
foreach (var e in errors.Take(4)) Console.WriteLine(e);
using var sites = new StreamWriter(Path.Combine(directory, "float-sites.tsv"));
sites.WriteLine("File\tMethod\tLines with typed numeric comparisons or calls");
using var bindings = args.Length > 1 ? new StreamWriter(Path.Combine(directory, "bindings.tsv")) : null;
foreach (var tree in trees)
{
    var model = compilation.GetSemanticModel(tree);
    var hits = new List<(string method, int line)>();
    foreach (var node in tree.GetRoot().DescendantNodes())
    {
        if (bindings != null && node is BaseObjectCreationExpressionSyntax creation &&
            model.GetOperation(creation) is IObjectCreationOperation { Type: INamedTypeSymbol type } operation &&
            type.Name == "SimpleReflectionPropertyHandler" && type.TypeArguments[0].ToString() is "float" or "float?")
        {
            var argsByName = operation.Arguments.Where(a => !a.IsImplicit).ToDictionary(a => a.Parameter!.Name);
            var path = argsByName["propertyName"].Value.ConstantValue;
            var comparer = "default";
            if (argsByName.TryGetValue("equals", out var equality))
            {
                comparer = equality.Value switch
                {
                    IDelegateCreationOperation { Target: IMethodReferenceOperation target } =>
                        target.Method.ContainingType.Name + "." + target.Method.Name,
                    IInvocationOperation factory => factory.Syntax.ToString(),
                    _ => "custom"
                };
            }
            var source = Path.GetRelativePath("DreadsMashedPatch", tree.FilePath).Replace('\\', '/');
            var number = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            bindings.WriteLine($"{type.TypeArguments[2].Name}\t{(path.HasValue ? path.Value : "?")}\t{type.TypeArguments[0]}\t{source}:{number}\t{comparer}");
        }
        IEnumerable<ExpressionSyntax> operands;
        if (node is BinaryExpressionSyntax b && b.OperatorToken.Text is "==" or "!=" or "<" or ">" or "<=" or ">=") operands = [b.Left, b.Right];
        else if (node is InvocationExpressionSyntax i && i.Expression is MemberAccessExpressionSyntax m &&
            Regex.IsMatch(m.Name.Identifier.Text, "Equal|Compare|Within|Contains|Round|Abs|Distinct|GroupBy|ToDictionary|GetHashCode|IndexOf|SingleToInt32Bits|DoubleToInt64Bits"))
            operands = i.ArgumentList.Arguments.Select(a => a.Expression).Prepend(m.Expression);
        else continue;
        if (operands.Any(x => Regex.IsMatch(model.GetTypeInfo(x).Type?.ToString() ?? "", @"\b(float|double|P\dFloat|Half)\b")))
            hits.Add((node.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier.Text ?? "-", node.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
    }
    foreach (var g in hits.GroupBy(h => h.method)) sites.WriteLine($"{Path.GetRelativePath("DreadsMashedPatch", tree.FilePath).Replace('\\', '/')}\t{g.Key}\t{string.Join(",", g.Select(h => h.line).Distinct())}");
}

return errors.Length == 0 ? 0 : 1;
