using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using StarModGen.Helpers;
using System.Collections.Immutable;
using System.Linq;

namespace StarModGen.Events;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class ModEventAnalyzer : DiagnosticAnalyzer
{
	private const string Category = "StarModGen";
	private const string AttributeName = "StarModGen.Lib.ModEventAttribute";

	public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
		=> [InstanceMember, InaccessibleMember];

	public override void Initialize(AnalysisContext ctx)
	{
		ctx.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
		ctx.EnableConcurrentExecution();

		ctx.RegisterCompilationStartAction(static start =>
		{
			if (start.Compilation.GetTypeByMetadataName(AttributeName) is not INamedTypeSymbol attr)
				return;

			start.RegisterSymbolAction(c => Analyze(c, attr), SymbolKind.Method, SymbolKind.Event);
		});
	}

	private static void Analyze(SymbolAnalysisContext ctx, INamedTypeSymbol attr)
	{
		var symbol = ctx.Symbol;

		if (!symbol.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attr)))
			return;

		var kind = symbol is IEventSymbol ? "Event" : "Method";
		var location = symbol.Locations.FirstOrDefault();

		if (!symbol.IsStatic)
			ctx.ReportDiagnostic(Diagnostic.Create(InstanceMember, location, kind, symbol.Name));

		if (!symbol.IsAccessible() || !symbol.ContainingType.IsAccessible())
			ctx.ReportDiagnostic(Diagnostic.Create(InaccessibleMember, location, kind, symbol.Name));
	}

	public static readonly DiagnosticDescriptor InstanceMember = new(
		"SMG0001",
		"ModEvent member must be static",
		"{0} '{1}' is marked with [ModEvent] but is not static, so it will not be registered",
		Category,
		DiagnosticSeverity.Warning,
		isEnabledByDefault: true
	);

	public static readonly DiagnosticDescriptor InaccessibleMember = new(
		"SMG0002",
		"ModEvent member must be accessible",
		"{0} '{1}' is marked with [ModEvent] but cannot be accessed by the generated EventBus; it and its containing type must be public or internal",
		Category,
		DiagnosticSeverity.Warning,
		isEnabledByDefault: true
	);
}
