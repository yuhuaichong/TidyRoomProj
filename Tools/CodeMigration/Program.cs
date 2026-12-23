using System.Text;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

// The tool resolves identifiers against Unity's actual compilation references.
// It does not perform textual identifier replacement in gameplay strings or assets.
var project = Path.GetFullPath(args.Length > 0 ? args[0] : "TidyRoomProj");
var apply = args.Contains("--apply");
var verifyCurrent = args.Contains("--verify-current");
var fromBaseline = args.Contains("--from-baseline");
if (fromBaseline && apply) throw new InvalidOperationException("Baseline replay writes a preview only.");
var archiveFolder = Path.GetFullPath(Path.Combine(project, "../Analysis/CodeMigration"));
var output = fromBaseline ? Path.Combine(archiveFolder, "replay-plan") : archiveFolder;
Directory.CreateDirectory(output);
var sourceFiles = Directory.GetFiles(Path.Combine(project, "Assets"), "*.cs", SearchOption.AllDirectories)
    .Where(p => !p.Contains("/Plugins/") && !p.Contains("\\Plugins\\") && (verifyCurrent || !Path.GetFileName(p).StartsWith("LxHdMigration")))
    .OrderBy(p => p, StringComparer.Ordinal).ToArray();
var original = sourceFiles.ToDictionary(p => p, File.ReadAllText);
if (fromBaseline)
{
    using var archive = ZipFile.OpenRead(Path.Combine(archiveFolder, "before-migration.zip"));
    original = archive.Entries.Where(e => e.FullName.EndsWith(".cs") && !e.FullName.EndsWith("LxHdMigrationAudit.cs") && !e.FullName.Contains("/Plugins/"))
        .ToDictionary(e => Path.GetFullPath(Path.Combine(project, e.FullName.Substring("TidyRoomProj/".Length))), e => { using var reader = new StreamReader(e.Open()); return reader.ReadToEnd(); });
    sourceFiles = original.Keys.OrderBy(p => p, StringComparer.Ordinal).ToArray();
    original = sourceFiles.ToDictionary(p => p, p => original[p]);
}
if (!verifyCurrent && !original.Values.Any(s => s.Contains("namespace TidyRoom") || s.Contains("namespace LargeCash")))
    throw new InvalidOperationException("This one-time migration has already been applied. Use the Unity audits to verify the current project.");
var rspFolder = Directory.GetDirectories(Path.Combine(project, "Library/Bee/artifacts"))
    .First(p => File.Exists(Path.Combine(p, "Assembly-CSharp.rsp")));
var options = File.ReadAllLines(Path.Combine(rspFolder, "Assembly-CSharp.rsp"))
    .Concat(File.ReadAllLines(Path.Combine(rspFolder, "Assembly-CSharp-Editor.rsp"))).ToArray();
var references = options.Where(s => s.StartsWith("-r:")).Select(s => s.Substring(3).Trim('"'))
    .Select(p => Path.IsPathRooted(p) ? p : Path.Combine(project, p))
    .Where(p => !Path.GetFileName(p).StartsWith("Assembly-CSharp"))
    .Concat(Directory.GetFiles(Path.Combine(project, "Library/ScriptAssemblies"), "*.dll")
        .Where(p => !Path.GetFileName(p).StartsWith("Assembly-CSharp")))
    .Distinct(StringComparer.OrdinalIgnoreCase).Where(File.Exists)
    .Select(p => MetadataReference.CreateFromFile(p)).ToArray();
var defines = options.Where(s => s.StartsWith("-define:")).Select(s => s.Substring(8)).Distinct().ToArray();
var contexts = new List<(string Name, CSharpCompilation Compilation)>();
foreach (string mode in new[] { "editor", "android", "editor-protobufcompat", "android-protobufcompat" })
{
    var symbols = mode.StartsWith("editor") ? defines : defines.Where(s => !s.StartsWith("UNITY_EDITOR") && !s.StartsWith("UNITY_STANDALONE"))
        .Append("UNITY_ANDROID").ToArray();
    if (mode.EndsWith("protobufcompat")) symbols = symbols.Append("GOOGLE_PROTOBUF_REFSTRUCT_COMPATIBILITY_MODE").ToArray();
    var parse = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: symbols);
    var trees = original.Where(p => mode.StartsWith("editor") || !p.Key.Contains(Path.DirectorySeparatorChar + "Editor" + Path.DirectorySeparatorChar))
        .Select(p => CSharpSyntaxTree.ParseText(p.Value, parse, p.Key)).ToArray();
    var compilation = CSharpCompilation.Create("MigrationInspection", trees, references,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
    var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    File.WriteAllLines(Path.Combine(output, "semantic-" + mode + (verifyCurrent ? "-final.txt" : "-before.txt")), errors.Select(d => d.ToString()));
    Console.WriteLine($"{mode}: {trees.Length} source files, {errors.Length} semantic errors before migration");
    if (errors.Length > 0) throw new InvalidOperationException("Resolve semantic compilation errors before migration.");
    contexts.Add((mode, compilation));
}
if (verifyCurrent)
{
    var logCounts = contexts[0].Compilation.GetTypeByMetadataName("UnityEditor.LogEntries")?.GetMembers("GetCountsByType").OfType<IMethodSymbol>().FirstOrDefault();
    if (logCounts != null) Console.WriteLine("Unity console counter order: " + string.Join(", ", logCounts.Parameters.Select(p => p.Name)));
    Console.WriteLine("Current editor and Android sources, including Protobuf compatibility branches, passed semantic compilation."); return;
}

var lifecycle = new HashSet<string>(("Awake Start Update LateUpdate FixedUpdate OnEnable OnDisable OnDestroy OnValidate Reset " +
    "OnApplicationPause OnApplicationFocus OnApplicationQuit OnGUI OnDrawGizmos OnDrawGizmosSelected " +
    "OnRectTransformDimensionsChange OnTransformParentChanged OnCanvasHierarchyChanged OnDidApplyAnimationProperties " +
    "OnBeforeSerialize OnAfterDeserialize OnPointerClick OnPointerDown OnPointerUp OnBeginDrag OnDrag OnEndDrag").Split(' '));
var reservedBridge = new HashSet<string>(new[] { "AcceptNotice", "OpenNoticeLink" });
var declarations = new Dictionary<string, (ISymbol Symbol, string Reason)>();
foreach (var (_, compilation) in contexts)
foreach (var tree in compilation.SyntaxTrees)
{
    var model = compilation.GetSemanticModel(tree);
    foreach (var node in tree.GetRoot().DescendantNodes())
    {
        ISymbol? symbol = Declaration(model, node);
        if (symbol == null || symbol.IsImplicitlyDeclared || symbol.Name == "value" && symbol is IParameterSymbol { IsImplicitlyDeclared: true }) continue;
        var key = Key(symbol);
        if (key == null || declarations.ContainsKey(key)) continue;
        declarations[key] = (symbol, Exclusion(symbol));
    }
}

// One vocabulary entry per original spelling also keeps overloads and private helper
// reflection strings consistent. Unity callback and data-contract exclusions remain per symbol.
var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
var occupied = new HashSet<string>(declarations.Values.Select(p => p.Symbol.Name), StringComparer.Ordinal);
foreach (var item in declarations.Values.Where(p => p.Reason == "").OrderBy(p => p.Symbol.Name, StringComparer.Ordinal))
{
    string name = item.Symbol.Name;
    if (dictionary.ContainsKey(name)) continue;
    string candidate = Vocabulary.Translate(name);
    while (occupied.Contains(candidate) || SyntaxFacts.GetKeywordKind(candidate) != SyntaxKind.None) candidate += "Entry";
    occupied.Add(candidate); dictionary[name] = candidate;
}
var renames = declarations.Where(p => p.Value.Reason == "")
    .ToDictionary(p => p.Key, p => dictionary[p.Value.Symbol.Name]);
var renamedMembers = declarations.Values.Where(p => p.Reason == "" && p.Symbol is IMethodSymbol or IFieldSymbol or IPropertySymbol)
    .Select(p => p.Symbol.Name).ToHashSet();
var protectedFields = declarations.Values.Where(p => p.Reason != "" && p.Symbol is IFieldSymbol)
    .Select(p => p.Symbol.Name).ToHashSet();
var edits = sourceFiles.ToDictionary(p => p, _ => new Dictionary<(int Start, int Length), string>());
var typeMigrations = new Dictionary<string, string>();
foreach (var entry in declarations.Where(p => p.Value.Symbol is INamedTypeSymbol && renames.ContainsKey(p.Key)))
{
    var type = (INamedTypeSymbol)entry.Value.Symbol;
    var chain = new Stack<string>();
    for (var parent = type; parent != null; parent = parent.ContainingType) chain.Push(Renamed(parent, renames) ?? parent.Name);
    typeMigrations[type.ToDisplayString()] = Namespace(type.ContainingNamespace.ToDisplayString(), type.Locations[0].SourceTree!.FilePath) + "." + string.Join(".", chain);
}

var attributedTypes = new HashSet<string>();
foreach (var (mode, compilation) in contexts)
foreach (var tree in compilation.SyntaxTrees)
{
    var root = tree.GetRoot(); var model = compilation.GetSemanticModel(tree); var changes = edits[tree.FilePath];
    void Add(TextSpan span, string text)
    {
        var key = (span.Start, span.Length);
        if (changes.TryGetValue(key, out string? existing) && existing != text)
        {
            if (existing.EndsWith(": " + text) || existing.EndsWith(" = " + text)) return;
            if (!(text.EndsWith(": " + existing) || text.EndsWith(" = " + existing)))
                throw new InvalidOperationException($"Conflicting edits {tree.FilePath}:{span} {existing}/{text}");
        }
        changes[key] = text;
    }
    foreach (var node in root.DescendantNodes())
    {
        if (node is NamespaceDeclarationSyntax ns)
        {
            Add(ns.Name.Span, Namespace(ns.Name.ToString(), tree.FilePath));
            continue;
        }
        if (node is NameSyntax nameSyntax && node.Ancestors().OfType<NamespaceDeclarationSyntax>().Any(n => n.Name.Span.Contains(node.Span))) continue;
        ISymbol? declared = Declaration(model, node);
        if (declared != null)
        {
            var token = Identifier(node);
            if (token != default && Renamed(declared, renames) is string replacement) Add(token.Span, replacement);
            if (declared is INamedTypeSymbol moved && node is ClassDeclarationSyntax && Key(moved) is string typeKey &&
                InheritsUnityObject(moved) && attributedTypes.Add(typeKey))
            {
                string annotation = "[global::UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: " +
                    SymbolDisplay.FormatLiteral(moved.ContainingNamespace.ToDisplayString(), true) +
                    ", sourceAssembly: \"Assembly-CSharp\", sourceClassName: " + SymbolDisplay.FormatLiteral(moved.Name, true) + ")]\n";
                Add(new TextSpan(node.SpanStart, 0), annotation);
            }
        }
        if (node is ConstructorDeclarationSyntax constructor)
        {
            var type = model.GetDeclaredSymbol(constructor)?.ContainingType;
            if (type != null && Renamed(type, renames) is string replacement) Add(constructor.Identifier.Span, replacement);
        }
        if (node is DestructorDeclarationSyntax destructor)
        {
            var type = model.GetDeclaredSymbol(destructor)?.ContainingType;
            if (type != null && Renamed(type, renames) is string replacement) Add(destructor.Identifier.Span, replacement);
        }
        if (node is IdentifierNameSyntax identifier && identifier.Identifier.ValueText != "var")
        {
            var info = model.GetSymbolInfo(identifier);
            var symbol = info.Symbol ?? (info.CandidateSymbols.Length > 0 ? info.CandidateSymbols[0] : null);
            if (symbol != null && Renamed(symbol, renames) is string replacement) Add(identifier.Identifier.Span, replacement);
        }
        if (node is GenericNameSyntax generic)
        {
            var info = model.GetSymbolInfo(generic);
            var symbol = info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
            if (symbol != null && Renamed(symbol, renames) is string replacement) Add(generic.Identifier.Span, replacement);
        }
        if (node is NameSyntax nsName && model.GetSymbolInfo(nsName).Symbol is INamespaceSymbol space &&
            (space.ToDisplayString() == "TidyRoom" || space.ToDisplayString() == "LargeCash" ||
                (space.ToDisplayString() == "TidyRoom.ServerProtocol" && nsName is QualifiedNameSyntax)))
        {
            // The largest namespace span wins when a qualified name contains its parent.
            Add(nsName.Span, Namespace(space.ToDisplayString(), tree.FilePath));
        }
        if (node is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            string value = literal.Token.ValueText;
            var invocation = literal.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault();
            string called = invocation?.Expression switch { MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText, IdentifierNameSyntax n => n.Identifier.ValueText, _ => "" };
            bool sourceTypeReflection = false;
            if (invocation?.Expression is MemberAccessExpressionSyntax access)
            {
                if (access.Expression is TypeOfExpressionSyntax targetType)
                    sourceTypeReflection = model.GetTypeInfo(targetType.Type).Type?.Locations.Any(l => l.IsInSource) == true;
                else if (called == "SendMessage")
                    sourceTypeReflection = model.GetTypeInfo(access.Expression).Type?.Locations.Any(l => l.IsInSource) == true;
            }
            bool reflection = (sourceTypeReflection && new[] { "GetField", "GetMethod", "GetProperty", "SendMessage" }.Contains(called)) ||
                new[] { "InvokeGame", "GetPrivate", "InvokePrivate" }.Contains(called);
            bool generatedInfo = literal.Ancestors().OfType<ObjectCreationExpressionSyntax>()
                .Any(c => c.Type.ToString().EndsWith("GeneratedClrTypeInfo"));
            bool renamedMember = renamedMembers.Contains(value);
            bool protectedField = protectedFields.Contains(value);
            if (dictionary.TryGetValue(value, out string? replacement) && ((reflection && renamedMember && !(called is "GetField" or "FindProperty" && protectedField)) || generatedInfo))
            {
                // Rewrite a reflection string only when at least one matching declaration is renamed.
                Add(literal.Span, SymbolDisplay.FormatLiteral(replacement, true));
            }
            else if (value.Contains("TidyRoom.") && literal.Ancestors().OfType<InvocationExpressionSyntax>().Any(i => i.Expression.ToString().EndsWith("GetType")))
            {
                string changed = value;
                foreach (var type in typeMigrations.OrderByDescending(p => p.Key.Length)) changed = changed.Replace(type.Key, type.Value);
                if (changed != value) Add(literal.Span, SymbolDisplay.FormatLiteral(changed, true));
            }
        }
        // Keep the names of inferred anonymous/tuple fields stable when the local is renamed.
        if (node is AnonymousObjectMemberDeclaratorSyntax { NameEquals: null, Expression: IdentifierNameSyntax inferred } anonymous)
        {
            if (Renamed(model.GetSymbolInfo(inferred).Symbol, renames) is string changed)
                Add(anonymous.Span, inferred.Identifier.ValueText + " = " + changed);
        }
    }
}

var fileMigrations = new Dictionary<string, string>();
var rewritten = new Dictionary<string, string>();
foreach (var file in sourceFiles)
{
    string text = original[file];
    var changes = edits[file].OrderBy(p => p.Key.Start).ThenByDescending(p => p.Key.Length).ToArray();
    var accepted = new List<KeyValuePair<(int Start, int Length), string>>();
    int end = -1;
    foreach (var edit in changes)
    {
        if (edit.Key.Start < end) continue;
        accepted.Add(edit); end = edit.Key.Start + edit.Key.Length;
    }
    foreach (var edit in accepted.AsEnumerable().Reverse())
        text = text.Remove(edit.Key.Start, edit.Key.Length).Insert(edit.Key.Start, edit.Value);
    bool importedRoot = false;
    text = Regex.Replace(text, @"(?m)^using LxHdCode;\r?\n", m => { if (importedRoot) return ""; importedRoot = true; return m.Value; });
    if (file.Contains(Path.DirectorySeparatorChar + "Editor" + Path.DirectorySeparatorChar) && !original[file].Contains("namespace "))
    {
        var parsed = CSharpSyntaxTree.ParseText(text).GetCompilationUnitRoot();
        int start = parsed.Members.First().SpanStart;
        text = text.Insert(start, "namespace LxHdCode.EditorTools\n{\n") + "\n}\n";
    }
    rewritten[file] = text;
    string filename = Path.GetFileNameWithoutExtension(file);
    string renamed = dictionary.TryGetValue(filename, out string? translated) ? translated : Vocabulary.Translate(filename);
    // Partial-class source files are named by their feature, independently of their containing type.
    if (renamed == filename) renamed += "Source";
    string destination = Path.Combine(Path.GetDirectoryName(file)!, renamed + ".cs");
    if (!fromBaseline && File.Exists(destination) && !sourceFiles.Contains(destination)) throw new IOException("Destination exists: " + destination);
    fileMigrations[file] = destination;
}
if (fileMigrations.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count() != sourceFiles.Length)
    throw new InvalidOperationException("Colliding source filenames");

// Compile both rewritten variants before touching the actual project.
foreach (var (mode, before) in contexts)
{
    var trees = before.SyntaxTrees.Select(t => CSharpSyntaxTree.ParseText(rewritten[t.FilePath], (CSharpParseOptions)t.Options, fileMigrations[t.FilePath]));
    var after = before.RemoveAllSyntaxTrees().AddSyntaxTrees(trees);
    var errors = after.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    File.WriteAllLines(Path.Combine(output, "semantic-" + mode + "-after.txt"), errors.Select(d => d.ToString()));
    Console.WriteLine($"{mode}: {errors.Length} semantic errors after migration");
    if (errors.Length > 0)
    {
        foreach (var file in rewritten) { string path = Path.Combine(output, "preview", Path.GetRelativePath(project, fileMigrations[file.Key])); Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, file.Value); }
        throw new InvalidOperationException("Migration preview failed; source files were not changed. Inspect semantic diagnostics.");
    }
}

var records = declarations.Select(p => new {
    kind = p.Value.Symbol.Kind.ToString(), original = p.Value.Symbol.Name,
    renamed = renames.GetValueOrDefault(p.Key), protectedReason = p.Value.Reason,
    source = Path.GetRelativePath(project, p.Value.Symbol.Locations.First(l => l.IsInSource).SourceTree!.FilePath).Replace('\\', '/'),
    symbol = p.Value.Symbol.ToDisplayString()
}).ToArray();
File.WriteAllText(Path.Combine(output, "symbols.json"), JsonSerializer.Serialize(records, new JsonSerializerOptions { WriteIndented = true }));
var mapping = new { types = typeMigrations, names = dictionary, files = fileMigrations.ToDictionary(p => Path.GetRelativePath(project, p.Key).Replace('\\', '/'), p => Path.GetRelativePath(project, p.Value).Replace('\\', '/')) };
File.WriteAllText(Path.Combine(output, "mapping.json"), JsonSerializer.Serialize(mapping, new JsonSerializerOptions { WriteIndented = true }));
if (fromBaseline)
    foreach (var file in rewritten) { string path = Path.Combine(output, "preview", Path.GetRelativePath(project, fileMigrations[file.Key])); Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, file.Value, new UTF8Encoding(false)); }
if (apply)
{
    foreach (var file in sourceFiles)
    {
        File.WriteAllText(file, rewritten[file], new UTF8Encoding(false));
        File.Move(file, fileMigrations[file]);
        if (File.Exists(file + ".meta")) File.Move(file + ".meta", fileMigrations[file] + ".meta");
    }
    // The script GUID remains unchanged; only explicit CLR identity and persistent
    // event method metadata may need to change in Unity's text serialization.
    foreach (string asset in Directory.GetFiles(Path.Combine(project, "Assets"), "*", SearchOption.AllDirectories)
        .Where(p => new[] { ".prefab", ".unity", ".asset", ".controller", ".anim" }.Contains(Path.GetExtension(p))))
    {
        string text = File.ReadAllText(asset); if (!text.StartsWith("%YAML")) continue;
        string changed = Regex.Replace(text, @"(?m)^(\s*m_EditorClassIdentifier:\s*Assembly-CSharp::)([^\r\n]+)", m =>
            m.Groups[1].Value + typeMigrations.GetValueOrDefault(m.Groups[2].Value.Trim(), m.Groups[2].Value));
        changed = Regex.Replace(changed, @"(?m)^(\s*m_TargetAssemblyTypeName:\s*)([^,\r\n]+)(, Assembly-CSharp[^\r\n]*\r?\n)(\s*m_MethodName:\s*)([^\r\n]+)", m => {
            string oldType = m.Groups[2].Value;
            if (!typeMigrations.TryGetValue(oldType, out string? newType)) return m.Value;
            string method = m.Groups[5].Value.Trim();
            return m.Groups[1].Value + newType + m.Groups[3].Value + m.Groups[4].Value +
                (renamedMembers.Contains(method) ? dictionary.GetValueOrDefault(method, method) : method);
        });
        if (changed != text) File.WriteAllText(asset, changed, new UTF8Encoding(false));
    }
}
Console.WriteLine($"{(apply ? "APPLIED" : "PREVIEW")}: {sourceFiles.Length} files, {renames.Count}/{declarations.Count} symbols renamed; protected {declarations.Count - renames.Count}.");

static string Namespace(string ns, string file) => ns switch {
    "<global namespace>" => "LxHdCode.EditorTools",
    "TidyRoom" or "LargeCash" => "LxHdCode",
    "TidyRoom.ServerProtocol" => "LxHdCode.ServerProtocol",
    _ => ns
};

static bool InheritsUnityObject(INamedTypeSymbol type)
{
    for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
        if (parent.ToDisplayString() == "UnityEngine.Object") return true;
    return false;
}

static string? Key(ISymbol? symbol)
{
    if (symbol == null) return null;
    if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor or MethodKind.Destructor } method) symbol = method.ContainingType;
    if (symbol is IMethodSymbol { ReducedFrom: not null } reduced) symbol = reduced.ReducedFrom;
    symbol = symbol.OriginalDefinition;
    var location = symbol.Locations.FirstOrDefault(l => l.IsInSource);
    return location == null ? null : location.SourceTree!.FilePath + "|" + location.SourceSpan.Start + "|" + symbol.Kind + "|" + symbol.Name;
}
static string? Renamed(ISymbol? symbol, Dictionary<string, string> renames) => Key(symbol) is string key ? renames.GetValueOrDefault(key) : null;
static ISymbol? Declaration(SemanticModel model, SyntaxNode node) => node switch {
    BaseTypeDeclarationSyntax n => model.GetDeclaredSymbol(n),
    DelegateDeclarationSyntax n => model.GetDeclaredSymbol(n),
    MethodDeclarationSyntax n => model.GetDeclaredSymbol(n),
    PropertyDeclarationSyntax n => model.GetDeclaredSymbol(n),
    EventDeclarationSyntax n => model.GetDeclaredSymbol(n),
    VariableDeclaratorSyntax n => model.GetDeclaredSymbol(n),
    ParameterSyntax n => model.GetDeclaredSymbol(n),
    TypeParameterSyntax n => model.GetDeclaredSymbol(n),
    SingleVariableDesignationSyntax n => model.GetDeclaredSymbol(n),
    ForEachStatementSyntax n => model.GetDeclaredSymbol(n),
    CatchDeclarationSyntax n => model.GetDeclaredSymbol(n),
    EnumMemberDeclarationSyntax n => model.GetDeclaredSymbol(n),
    LocalFunctionStatementSyntax n => model.GetDeclaredSymbol(n),
    _ => null
};
static SyntaxToken Identifier(SyntaxNode node) => node switch {
    BaseTypeDeclarationSyntax n => n.Identifier, DelegateDeclarationSyntax n => n.Identifier,
    MethodDeclarationSyntax n => n.Identifier, PropertyDeclarationSyntax n => n.Identifier,
    EventDeclarationSyntax n => n.Identifier, VariableDeclaratorSyntax n => n.Identifier,
    ParameterSyntax n => n.Identifier, TypeParameterSyntax n => n.Identifier,
    SingleVariableDesignationSyntax n => n.Identifier, ForEachStatementSyntax n => n.Identifier,
    CatchDeclarationSyntax n => n.Identifier, EnumMemberDeclarationSyntax n => n.Identifier,
    LocalFunctionStatementSyntax n => n.Identifier, _ => default
};
string Exclusion(ISymbol symbol)
{
    bool External(ISymbol s) => s.Locations.All(l => !l.IsInSource);
    var containing = symbol.ContainingType;
    if (symbol is IFieldSymbol && containing?.TypeKind == TypeKind.Enum &&
        containing.ToDisplayString() is "TidyRoom.RoomUnlockCost" or "TidyRoom.RoomRewardCurrency")
        return "Enum names consumed by existing external JSON strings";
    if (symbol is IFieldSymbol field && !field.IsStatic && !field.IsConst && !field.IsReadOnly &&
        (field.DeclaredAccessibility == Accessibility.Public || field.GetAttributes().Any(a => a.AttributeClass?.Name is "SerializeField" or "SerializeReference")))
        return "Serialized/JSON/config field; preserve persisted data and inspector bindings";
    if (symbol is IMethodSymbol method)
    {
        if (reservedBridge.Contains(method.Name) || method.GetAttributes().Any(a => a.AttributeClass?.Name == "PreserveAttribute")) return "Native bridge or preserved entry point";
        for (var type = containing; type != null; type = type.BaseType)
            if (type.ToDisplayString() == "UnityEngine.MonoBehaviour" && lifecycle.Contains(method.Name)) return "Unity lifecycle callback";
        if (method.OverriddenMethod != null && External(method.OverriddenMethod)) return "External virtual contract";
        if (method.ExplicitInterfaceImplementations.Any(External)) return "External interface contract";
    }
    if (symbol is IPropertySymbol property)
    {
        if (property.OverriddenProperty != null && External(property.OverriddenProperty)) return "External virtual contract";
        if (property.ExplicitInterfaceImplementations.Any(External)) return "External interface contract";
    }
    if (symbol is IMethodSymbol or IPropertySymbol or IEventSymbol && containing != null)
        foreach (var contract in containing.AllInterfaces.Where(External))
            foreach (var member in contract.GetMembers())
                if (SymbolEqualityComparer.Default.Equals(containing.FindImplementationForInterfaceMember(member)?.OriginalDefinition, symbol.OriginalDefinition))
                    return "External interface contract";
    return "";
}

static class Vocabulary
{
    static readonly Dictionary<string, string> Words = new(StringComparer.OrdinalIgnoreCase);
    static Vocabulary()
    {
        // Deliberately readable, related terms; never random identifiers or encoded strings.
        string terms = "Room=Chamber Game=Session Tidy=Orderly Large=Grand Cash=Payout App=Application World=Scene Label=Caption " +
            "Board=Playfield Piece=Tile Audio=Sound Clip=Sample Type=Kind Ui=Interface Prefab=Template Preview=Display Camera=Lens " +
            "Config=Settings Configuration=Settings Map=Chart Level=Stage Item=Object Feedback=Response Interstitials=AdBreaks Hint=Clue " +
            "Floating=Hovering Text=Copy Flight=Transit View=Panel Views=Panels Special=Featured Offers=Deals Progress=Advance " +
            "Policy=Rules Shake=Jolt Path=Route Effects=Visuals Server=Backend Snapshot=Checkpoint Details=Facts Session=Connection " +
            "Anchor=Pivot Screens=Pages Failure=Loss Remote=Online Store=Repository Dialog=Popup Presentation=Display Curved=Arched " +
            "Purchases=Orders Continue=Resume Conditions=Predicates Commercialization=Monetization Commercial=Commerce Coin=Token " +
            "Collection=Gathering Category=Group Tooltip=Tip Catalog=Directory Button=Control Bonuses=Boosters Basket=Container " +
            "Flow=Sequence Complete=Finish Completion=Finishing Avatar=Portrait Grid=Matrix Ads=Adverts Notifications=Reminders " +
            "Badge=Emblem Notice=Announcement Campaign=Promotion Loop=Cycle Profile=Identity Pickup=Gather Order=Demand Selection=Choice " +
            "Editing=Revision Rules=Criteria Support=Assistance Mail=Letter Sun=Solar Rays=Beams Win=Victory Tutorial=Lesson " +
            "Hand=Pointer Tray=Rack Unlock=Release Motion=Movement Timer=Clock Unlocks=Releases Version=Revision " +
            "Withdraw=Redeem Withdrawal=Redemption Guide=Walkthrough Content=Body Reflow=Arrange Receipt=Voucher Coordinator=Organizer " +
            "Confirm=Approve Binding=Link Account=Wallet Waiting=Pending Spinner=Rotator Graphic=Drawing Overlay=Layer Task=Mission " +
            "List=Sequence Model=Data Spotlight=Highlight Source=Origin Widget=Element Region=Zone Modal=Popup Identity=Signature " +
            "Click=Tap Screen=Display Safe=Usable Area=Region Backdrop=Background Rounded=Curved Panel=Pane Reward=Prize " +
            "Sparkles=Glints Paper=Confetti Halo=Glow Claim=Collect Celebration=Festivity Mark=Stamp Viewport=Frame Fit=Adapt " +
            "Factory=Builder Switch=Toggle Layout=Arrangement Newbie=Beginner Intro=Welcome Controller=Director Money=Funds " +
            "Interval=Period Rewards=Prizes Local=Device Defines=Constants Canvas=Surface Channel=Stream Images=Pictures " +
            "Arrival=Landing Business=Commerce Client=Agent Big=Broad Barrage=Ticker Toast=Message Advertisement=Advert Gateway=Bridge " +
            "Request=Query Response=Reply Result=Outcome Retry=Repeat Handling=Strategy Exception=Fault Commands=Operations " +
            "Purchase=Payment Verifier=Validator Verification=Validation Inventory=Stock Directive=Instruction Common=Shared " +
            "Dailygift=DailyBonus Leaderboard=Rankings Liveops=LiveEvents Login=SignIn Marketing=Promotion Mastersleague=ChampionLeague " +
            "Ping=Heartbeat Remoteconfig=OnlineSettings Specialoffer=FeaturedDeal Sugarrush=SweetSprint Sync=Reconcile " +
            "RequestReflection=QueryReflection Adstats=AdvertMetrics Kvp=KeyValues Ad=Advert Continuation=Resumption " +
            "Set=Assign Get=Read Find=Locate Load=Fetch Save=Persist Open=Enter Close=Dismiss Show=Present Hide=Conceal " +
            "Clear=Reset Build=Assemble Create=Construct Update=Refresh Bind=Attach Init=Prepare Initialize=Prepare " +
            "Start=Begin Stop=Halt Play=Run Apply=Use Remove=Discard Add=Append Insert=Place Count=Total Amount=Quantity " +
            "Number=Ordinal Name=Title Key=Code Value=Entry Data=Record State=Status Ready=Prepared Active=Enabled " +
            "Current=Present Previous=Prior Next=Following Last=Latest First=Earliest Before=Earlier After=Later " +
            "Has=Contains Is=Check Can=Allow Try=Attempt Use=Enable With=Including Without=Excluding From=Using " +
            "To=Toward At=On By=Via For=Regarding Of=Regarding In=Within Out=Outside Default=Standard Original=Initial " +
            "Cached=Stored Cache=Storage Pending=Queued Enabled=Allowed Disabled=Blocked Visible=Shown Hidden=Concealed " +
            "Selected=Chosen Available=Accessible Finished=Completed Failed=Rejected Changed=Modified Removed=Discarded " +
            "Position=Location Rotation=Orientation Scale=Size Size=Extent Width=Breadth Height=Altitude Length=Span " +
            "Time=Moment Seconds=Duration Delay=Pause Duration=Timespan Speed=Rate Index=Offset Offset=Shift Target=Destination " +
            "Root=Base Parent=Owner Child=Descendant Children=Descendants Transform=Pose Object=Entity Objects=Entities " +
            "Color=Tint Tint=Shade Material=Surface Sprite=Image Image=Picture Texture=Bitmap Font=Typeface Style=Appearance " +
            "Icon=Symbol Title=Heading Caption=Legend Description=Summary Message=Notification Error=Issue Errors=Issues " +
            "Callback=Handler Completed=Done Success=Accepted Valid=Sound Invalid=Malformed Check=Inspect Validate=Assess " +
            "Require=Assert Record=Capture Tick=Pulse TickConfig=PulseSettings TickCount=PulseTotal Total=Aggregate " +
            "Input=Entry Output=Exit Point=Spot Center=Middle Left=West Right=East Top=Upper Bottom=Lower " +
            "Min=Minimum Max=Maximum Clamp=Limit Reset=Restore Refresh=Renew Release=Free Resolve=Determine Compute=Calculate " +
            "Read=Decode Write=Encode Parse=Interpret Serialize=Pack Deserialize=Unpack Copy=Duplicate Clone=Replicate " +
            "Equals=Matches Compare=Contrast Hash=Digest Code=Tag Reflection=Introspection Descriptor=Schema Parser=Reader " +
            "Field=Member Fields=Members Byte=Octet Bytes=Octets String=Literal Bool=Flag Int=Integer Enum=Enumeration " +
            "Optional=Nullable Repeated=Recurring Oneof=Union Unknown=Unrecognized Merge=Combine Calculate=Measure " +
            "Transport=Carrier Token=Credential Timeout=Deadline Cancel=Abort Cancellation=Abortion Attempt=Trial " +
            "Envelope=Packet Payload=Contents Endpoint=Address Http=Network Url=Address Uri=Resource " +
            "Rewarded=Incentivized Placement=Slot Outcome=Resolution Provider=Supplier Notification=Reminder " +
            "Coins=Tokens Lives=Hearts Life=Heart BasketOrders=ContainerDemands BasketCounts=ContainerTotals " +
            "Capacity=Limit Reserve=Hold RemovedCount=DiscardedTotal Pieces=Tiles PieceCount=TileTotal " +
            "Username=DisplayName User=Player UserId=PlayerCode UserData=PlayerRecord TutorialLevel=LessonStage " +
            "TutorialShown=LessonDisplayed Sound=Audio Music=Melody Settings=Preferences Vibration=Haptics " +
            "Accept=Approve Accepted=Approved Terms=Agreement Privacy=Confidentiality Agree=Consent " +
            "Assets=Resources Project=Workspace Audit=Inspection Editor=Authoring Acceptance=Assurance " +
            "Helpers=Utilities Helper=Utility Defaults=Standards Backfill=Fill Integration=Connection Landing=Arrival " +
            "WinTitle=VictoryHeading WinReward=VictoryPrize Delivery=Handover Review=Inspection Bridge=Adapter " +
            "Native=Platform Authored=Prepared Authoring=Composition Author=Compose Standard=Regular Tall=Long " +
            "Wide=Broad Phone=Handset Format=Pattern Ensure=Guarantee Schedule=Plan History=Timeline Entry=Element " +
            "Rule=Criterion Rows=Lines Row=Line Mode=Variant Nodes=Elements Node=Element Steps=Phases Step=Phase " +
            "Elapsed=Passed Remaining=Left Anim=Tween Animation=Transition Animate=Tween Ease=Smooth Curve=Arc " +
            "Pathway=Route Bound=Attached Bounds=Limits Match=Pair Matching=Pairing Expected=Anticipated " +
            "Minimum=LowerLimit Maximum=UpperLimit Threshold=Boundary Multiplier=Factor Bonus=Boost Offer=Deal " +
            "Private=Internal Public=Exposed Static=Shared Long=Extended Float=Decimal Int32=SignedInteger Int64=LongInteger " +
            "MoneyText=FundsCaption Footer=Footnote Header=Heading Mesh=Geometry Vertex=Corner Geometry=Shape " +
            "EnabledState=AllowedStatus LoadSound=FetchAudio Persist=Commit Prepare=Arrange Shutdown=Terminate " +
            "Simulate=Emulate Test=Trial Manual=Controlled Facts=Evidence FactsCount=EvidenceTotal Status=Condition " +
            "Report=Summary Reports=Summaries ReadyFrames=PreparedFrames Frames=Cycles Frame=Cycle Process=Handle " +
            "Direction=Bearing Distance=Separation Drag=Swipe Moved=Shifted Moving=Shifting Press=Push Pointer=Cursor " +
            "Touch=Contact ScreenPoint=DisplaySpot Delta=Difference Zoom=Magnification Pan=Scroll Pinch=Spread " +
            "Transition=Passage Coroutine=Routine Running=Executing Watching=Observing InitializeRemote=PrepareOnline";
        foreach (var term in terms.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var pair = term.Split('='); Words[pair[0]] = pair[1]; }
    }
    public static string Translate(string name)
    {
        string trimmed = name.TrimStart('_');
        if (trimmed.Length == 0) return "ignoredEntry";
        var segments = Regex.Matches(trimmed, @"[A-Z]+(?=[A-Z][a-z]|[0-9]|$)|[A-Z]?[a-z]+|[0-9]+|_+");
        var builder = new StringBuilder(); bool changed = false;
        foreach (Match match in segments)
        {
            string word = match.Value;
            if (Words.TryGetValue(word, out string? related)) { builder.Append(related); changed = true; }
            else builder.Append(char.ToUpperInvariant(word[0]) + word.Substring(1));
        }
        string translated = builder.Length == 0 ? trimmed + "Entry" : builder.ToString();
        if (!changed || translated.Equals(trimmed, StringComparison.OrdinalIgnoreCase)) translated += "Entry";
        if (char.IsLower(name.TrimStart('_')[0])) translated = char.ToLowerInvariant(translated[0]) + translated.Substring(1);
        if (name.StartsWith('_')) translated = "_" + translated;
        if (translated == name) translated += "Entry";
        return translated;
    }
}
