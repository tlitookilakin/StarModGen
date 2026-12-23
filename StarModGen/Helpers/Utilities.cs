using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

namespace StarModGen.Helpers;

internal static class Utilities
{
	public static readonly SymbolDisplayFormat StaticCallFormat = new(
		globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
		typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
		genericsOptions: SymbolDisplayGenericsOptions.None,
		memberOptions: SymbolDisplayMemberOptions.IncludeContainingType,
		miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
	);

	public static readonly SymbolDisplayFormat TypeArgFormat =
		SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
		SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	public static PropertyData GetMeta(this IPropertySymbol p, PropertyDeclarationSyntax d)
	{
		var ns = p.ContainingNamespace;

		return new(
			ns.IsGlobalNamespace ? null : ns.ToDisplayString(),
			p.ContainingType.GetMeta(),
			d.Modifiers.ToString(),
			p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat
				.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier)),
			p.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
				.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
			Name: p.Name
		);
	}

	public static TypeData GetMeta(this INamedTypeSymbol t)
	{
		var ns = t.ContainingNamespace;

		return new(
			ns.IsGlobalNamespace ? null : ns.ToDisplayString(),
			t.Name,
			t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
			t.ToHintName()
		);
	}

	public static string ToHintName(this INamedTypeSymbol type)
	{
		var sb = new StringBuilder();

		var ns = type.ContainingNamespace;
		if (ns is { IsGlobalNamespace: false })
			sb.Append(ns.ToDisplayString()).Append('.');

		foreach (var c in type.MetadataName)
			sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');

		return sb.Append(".impl.cs").ToString();
	}

	public static IncrementalValuesProvider<EquatableGroup<K, V>> GroupBy<K, V>(this IncrementalValuesProvider<V> source, 
		Func<V, K> getKey, IComparer<K> comparer, Func<IGrouping<K, V>, IOrderedEnumerable<V>> orderItems
	)
		where V : IEquatable<V>
		where K : IEquatable<K>
	{
		return source
			.Collect()
			.SelectMany((all, _) => all
				.GroupBy(getKey)
				.OrderBy(static g => g.Key, comparer)   // fixed order
				.Select(g => new EquatableGroup<K, V>(
					g.Key,
					new EquatableArray<V>([.. orderItems(g)])
				))
				.ToImmutableArray());
	}

	public static string FieldModifiers(this PropertyData p)
	{
		return p.Modifiers.Replace("partial", "").Replace("public", "private").Replace("internal", "private");
	}

	public static IncrementalValueProvider<string> SelectRootNamespace(this IncrementalGeneratorInitializationContext ctx)
	{
		return
			ctx.AnalyzerConfigOptionsProvider
			.Combine(ctx.CompilationProvider)
			.Select(static (v, c) => v.Left.GlobalOptions.RootNamespace(v.Right.AssemblyName));
	}

	public static string RootNamespace(this AnalyzerConfigOptions o, string? assembly)
	{
		if (o.TryGetValue("build_property.StarModGen_Namespace", out var v) && !string.IsNullOrEmpty(v))
			return v.Trim() + '.';

		if (o.TryGetValue("build_property.RootNamespace", out v) && !string.IsNullOrEmpty(v))
			return v.Trim() + '.';

		return assembly + '.';
	}

	public static bool IsCallable(this IMethodSymbol method)
	{
		return 
			method.IsStatic && method.MethodKind is MethodKind.Ordinary && !method.IsGenericMethod && 
			method.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal;
	}

	public static string AsCall(this IMethodSymbol method)
	{
		return method.ToDisplayString(StaticCallFormat);
	}

	public static bool AnyInherited(this ITypeSymbol? type, Func<ITypeSymbol, bool> predicate)
	{
		for (; type != null; type = type.ContainingType)
			if (predicate(type))
				return true;
		return false;
	}
}
