using Blazing.Mediator.SourceGenerators.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;

namespace Blazing.Mediator.Tests.Generation;

/// <summary>
/// Runs the source generator over a small consumer compilation with documentation diagnostics on, so a generated
/// public member without an XML doc comment fails here rather than as CS1591 in every consumer that documents its code.
/// </summary>
public class GeneratedDocumentationTests
{
    private const string ConsumerSource = """
        using System.Threading;
        using System.Threading.Tasks;
        using Blazing.Mediator;

        namespace Consumer;

        /// <summary>A query used to make the generator emit its registration code.</summary>
        public sealed record PingQuery : IRequest<string>;

        /// <summary>Handles <see cref="PingQuery"/>.</summary>
        public sealed class PingQueryHandler : IRequestHandler<PingQuery, string>
        {
            /// <inheritdoc />
            public Task<string> Handle(PingQuery request, CancellationToken cancellationToken = default) => Task.FromResult("pong");
        }
        """;

    [Fact]
    public void GeneratedCode_DocumentsEveryPublicMember()
    {
        var parseOptions = CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Diagnose);
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [CSharpSyntaxTree.ParseText(ConsumerSource, parseOptions)],
            ConsumerReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(
            [new IncrementalMediatorGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var generatedCompilation, out _);

        var generatedTrees = generatedCompilation.SyntaxTrees.Where(tree => !compilation.SyntaxTrees.Contains(tree)).ToList();
        generatedTrees.ShouldNotBeEmpty();
        generatedTrees.ShouldContain(tree => tree.ToString().Contains("IServiceCollection AddMediator(", StringComparison.Ordinal));

        var undocumented = generatedCompilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Id == "CS1591" && diagnostic.Location.SourceTree is { } tree && generatedTrees.Contains(tree))
            .Select(diagnostic => diagnostic.ToString())
            .ToList();

        undocumented.ShouldBeEmpty();
    }

    private static IEnumerable<MetadataReference> ConsumerReferences()
    {
        var platformAssemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return platformAssemblies
            .Append(typeof(IMediator).Assembly.Location)
            .Append(typeof(IServiceCollection).Assembly.Location)
            .Append(typeof(ServiceCollection).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path));
    }
}
