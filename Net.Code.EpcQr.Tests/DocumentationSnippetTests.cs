using System.Globalization;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Syntax;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Net.Code.EpcQr.Tests;

/// <summary>
/// Compiles every C# example in docs/ as a program of its own, against the library as it is now. An example that says
/// what it prints (<c>Console.WriteLine(x); // 42</c>, or comment lines right after a line that prints or a closing
/// brace) is also run, in the invariant culture. A block marked <c>```csharp fragment</c> is skipped.
/// </summary>
[NotInParallel]
public sealed partial class DocumentationSnippetTests
{
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    private static readonly Lazy<MetadataReference[]> References = new(() =>
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Append(Path.Combine(AppContext.BaseDirectory, "Net.Code.EpcQr.dll"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path)),
    ]);

    [Test]
    public async Task Every_example_compiles_and_prints_what_it_says()
    {
        var problems = new List<string>();
        foreach (var page in Directory.EnumerateFiles(Repository.Docs, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            foreach (var block in Markdown.Parse(File.ReadAllText(page)).Descendants<FencedCodeBlock>())
            {
                if (block.Info is "csharp" && !(block.Arguments ?? "").Contains("fragment", StringComparison.Ordinal))
                {
                    problems.AddRange(Problems(block.Lines.ToString()).Select(p => $"{Path.GetFileName(page)}:{block.Line + 1} {p}"));
                }
            }
        }

        await Assert.That(problems.Count == 0).IsTrue().Because(string.Join(Environment.NewLine, problems));
    }

    [Test]
    [Arguments("Console.WriteLine(1 + 1); // 2", 0)]
    [Arguments("Console.WriteLine(1 + 1); // 3", 1)]
    [Arguments("foreach (var x in new[] { 2, 3 })\n{\n    Console.WriteLine(x);\n}\n// 2\n// 3", 0)]
    [Arguments("Missing.Call();", 1)]
    public async Task A_wrong_example_is_found(string code, int problems)
    {
        await Assert.That(Problems(code).Count).IsEqualTo(problems);
    }

    private static List<string> Problems(string code)
    {
        var compilation = CSharpCompilation.Create(
            "Snippet" + Guid.NewGuid().ToString("N"),
            [CSharpSyntaxTree.ParseText(code, ParseOptions), CSharpSyntaxTree.ParseText(ImplicitUsings, ParseOptions)],
            References.Value,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        var errors = compilation.Emit(image).Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        if (errors.Count > 0)
        {
            return [$"does not compile: {string.Join("; ", errors.Take(5))}"];
        }

        var expected = ExpectedOutput(code);
        if (expected.Count == 0)
        {
            return [];
        }

        var actual = Run(image.ToArray());
        return actual.SequenceEqual(expected)
            ? []
            : [$"prints '{string.Join(" | ", actual)}' but its comments say '{string.Join(" | ", expected)}'"];
    }

    /// <summary>The lines an example says it prints, in order.</summary>
    private static List<string> ExpectedOutput(string code)
    {
        var expected = new List<string>();
        var printed = false;
        foreach (var line in code.ReplaceLineEndings("\n").Split('\n').Select(l => l.Trim()))
        {
            if (PrintsComment().Match(line) is { Success: true } inline)
            {
                expected.Add(inline.Groups["output"].Value.Trim());
                printed = false;
            }
            else if (printed && line.StartsWith("//", StringComparison.Ordinal))
            {
                expected.Add(line[2..].Trim());
            }
            else
            {
                printed = line == "}" || PrintsStatement().IsMatch(line);
            }
        }

        return expected;
    }

    private static List<string> Run(byte[] image)
    {
        var entry = System.Reflection.Assembly.Load(image).EntryPoint!;
        var original = Console.Out;
        var culture = CultureInfo.CurrentCulture;
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        // What an example prints is what the test checks, so it goes to this writer; the finally block puts TUnit's back.
#pragma warning disable TUnit0055
        Console.SetOut(output);
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            if (entry.Invoke(null, entry.GetParameters().Length == 0 ? null : [Array.Empty<string>()]) is Task task)
            {
                task.GetAwaiter().GetResult();
            }
        }
        finally
        {
            Console.SetOut(original);
            CultureInfo.CurrentCulture = culture;
        }
#pragma warning restore TUnit0055

        return [.. output.ToString().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Select(line => line.Trim())];
    }

    [GeneratedRegex(@"^Console\.Write(Line)?\(.*\);\s*//\s*(?<output>.+)$")]
    private static partial Regex PrintsComment();

    [GeneratedRegex(@"^Console\.Write(Line)?\(.*\);$")]
    private static partial Regex PrintsStatement();
}
