using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using StarModGen.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace StarModGen.Config;

[Generator]
public class Generator : IIncrementalGenerator
{
	public void Initialize(IncrementalGeneratorInitializationContext ctx)
	{
		var configsWithProps = ctx.SyntaxProvider.ForAttributeWithMetadataName(
			"StarModGen.Lib.ConfigAttribute",
			static (n, _) => n is ClassDeclarationSyntax c && c.Modifiers.Any(SyntaxKind.PartialKeyword),
			GetPropertiesOf
		);

		var configs = ctx.SyntaxProvider.ForAttributeWithMetadataName(
			"StarModGen.Lib.ConfigAttribute",
			static (n, _) => n is ClassDeclarationSyntax c && c.Modifiers.Any(SyntaxKind.PartialKeyword),
			static (ctx, c) => ((INamedTypeSymbol)ctx.TargetSymbol).GetMeta()
		);

		var root = ctx.SelectRootNamespace();

		ctx.RegisterSourceOutput(configs.Combine(root), (ctx, v) => 
		{
			var (cfg, root) = v;
			ctx.AddSource($"stub.{cfg.HintName}", new ConfigStubTemplate(cfg, root).TransformText());
		});

		ctx.RegisterSourceOutput(root, (ctx, root) => 
		{
			ctx.AddSource("IGMCM", new GmcmTemplate(root).TransformText());
		});

		ctx.RegisterImplementationSourceOutput(configsWithProps.Combine(root), (ctx, v) =>
		{
			var (props, root) = v;
			var pgroup = props!.Values.GroupBy(p => p.Page);
			IEnumerable<string> imports = props.Values.Select(p => p.EnumNamespace).Where(n => n != null && n != props.Key.Namespace)!;

			ctx.AddSource(props.Key.HintName, new ConfigTemplate(props.Key, root, pgroup, imports).TransformText());
		});
	}

	private static EquatableGroup<TypeData, ConfigProperty>? GetPropertiesOf(GeneratorAttributeSyntaxContext ctx, CancellationToken c)
	{
		if (ctx.TargetSymbol is not INamedTypeSymbol type)
			return null;

		List<ConfigProperty> props = [];

		foreach (var m in type.GetMembers())
		{
			if (m is not IPropertySymbol { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false } p)
				continue;

			if (!TryGetValueType(p.Type, out var vtype))
				continue;

			if (p.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(c) is not PropertyDeclarationSyntax node)
				continue;

			string? page = null;
			string? min = "null";
			string? max = "null";
			string? step = "null";

			string? enumspace = 
				vtype is ConfigValueType.Enum && p.Type.ContainingNamespace is { IsGlobalNamespace: false} ns 
				? ns.ToDisplayString() : null;

			string? enumName = vtype is ConfigValueType.Enum ? p.Type.Name : null;

			foreach (var attr in p.GetAttributes())
			{
				if (attr.AttributeClass?.ContainingNamespace is not { Name: "Lib", ContainingNamespace: { Name: "StarModGen", ContainingNamespace.IsGlobalNamespace: true } })
					continue;

				switch (attr.AttributeClass.Name)
				{
					case "ConfigPageAttribute":
						page = attr.ConstructorArguments[0].ToCSharpString();
						break;

					case "ConfigRangeAttribute":
						foreach(var arg in attr.NamedArguments)
						{
							switch (arg.Key)
							{
								case "Min": min = arg.Value.ToCSharpString(); break;
								case "Max": max = arg.Value.ToCSharpString(); break;
								case "Step": step = arg.Value.ToCSharpString(); break;
							}
						}
						break;
				}
			}

			props.Add(new(p.GetMeta(node), vtype, node.Initializer?.Value.ToString() ?? "default", min, step, max, page, enumspace, enumName));
		}

		return new(type.GetMeta(), new([.. props]));
	}

	private static bool TryGetValueType(ITypeSymbol type, out ConfigValueType valueType)
	{
		valueType = type switch
		{
			{ SpecialType: SpecialType.System_Boolean } => ConfigValueType.Bool,
			{ SpecialType: SpecialType.System_String } => ConfigValueType.String,
			{ SpecialType: SpecialType.System_Single } => ConfigValueType.Float,
			{ SpecialType: SpecialType.System_Int32 } => ConfigValueType.Int,
			{ TypeKind: TypeKind.Enum } => ConfigValueType.Enum,
			{ Name: "KeybindList" } when IsSmapiType(type) => ConfigValueType.KeybindList,
			{ Name: "SButton", ContainingNamespace: { Name: "StardewModdingAPI", ContainingNamespace.IsGlobalNamespace: true } } => ConfigValueType.Keybind,
			_ => ConfigValueType.None
		};

		return valueType != ConfigValueType.None;
	}

	private static bool IsSmapiType(ITypeSymbol type) => type is
	{
		ContainingType: null,
		ContainingNamespace:
		{
			Name: "Utilities",
			ContainingNamespace: { Name: "StardewModdingAPI", ContainingNamespace.IsGlobalNamespace: true }
		}
	};
}
