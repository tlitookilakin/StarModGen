using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using StarModGen.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace StarModGen.Assets;

[Generator]
public class Generator : IIncrementalGenerator
{
	public void Initialize(IncrementalGeneratorInitializationContext ctx)
	{
		IncrementalValuesProvider<AssetProperty> rawProps = ctx.SyntaxProvider.ForAttributeWithMetadataName(
			"StarModGen.Lib.AssetAttribute",
			(n, _) => n is PropertyDeclarationSyntax p && p.Modifiers.Any(SyntaxKind.PartialKeyword),
			CreateAssetProperty
		)
		.Where(static m => m is not null)!;

		var props = rawProps
		.GroupBy(
			static p => p.Prop.ContainingType.FullName, 
			StringComparer.Ordinal, 
			static g => g.OrderBy(static i => i!.Prop.Name, StringComparer.Ordinal)
		)
		.Where(static g => g.Values.Length != 0);

		IncrementalValuesProvider<AssetMethod> assetEdits =
			ctx.SyntaxProvider.ForAttributeWithMetadataName(
				"StarModGen.Lib.AssetEditAttribute",
				(n, _) => n is MethodDeclarationSyntax m,
				GetAssetMethod
			)
			.Where(a => a != null)!;

		IncrementalValuesProvider<AssetMethod> assetLoads =
			ctx.SyntaxProvider.ForAttributeWithMetadataName(
				"StarModGen.Lib.AssetLoadAttribute",
				(n, _) => n is MethodDeclarationSyntax m,
				GetAssetMethod
			)
			.Where(a => a != null)!;

		IncrementalValuesProvider<LocalFile> files = ctx.AdditionalTextsProvider
			.Combine(ctx.AnalyzerConfigOptionsProvider)
			.Select(FromLocalFile)
			.Where(static f => f != null)!;

		var root = ctx.SelectRootNamespace();

		var allAssets =
			assetEdits.Collect()
			.Combine(assetLoads.Collect())
			.Combine(files.Collect())
			.Combine(rawProps.Collect())
			.Combine(root);


		ctx.RegisterSourceOutput(root, static (ctx, root) => 
		{
			ctx.AddSource("AssetHelper.Static", new AssetHelperTemplate(root).TransformText());
			ctx.AddSource("HotReload.Static", new HotReloadTemplate(root).TransformText());
		});

		ctx.RegisterSourceOutput(props.Combine(root), static (ctx, v) =>
		{
			var (pg, root) = v;
			var type = pg.Values[0].Prop.ContainingType;
			ctx.AddSource(type.HintName, new PropertyTemplate(type, pg.Values, root).TransformText());
		});

		ctx.RegisterImplementationSourceOutput(allAssets, static (ctx, v) =>
		{
			var ((((edits, loads), locals), propz), root) = v;

			Dictionary<string, AssetData> data = [];

			foreach (var ed in edits)
			{
				if (data.TryGetValue(ed.Asset, out var item))
					item.Edits.Add(ed.Name);
				else
					data[ed.Asset] = new(ed.Asset, null, null, null, [], [ed.Name]);
			}

			foreach (var load in loads)
			{
				if (data.TryGetValue(load.Asset, out var item))
					item.Loader = load.Name;
				else
					data[load.Asset] = new(load.Asset, null, null, load.Name, [], []);
			}

			foreach (var local in locals)
			{
				var asset = $"\"{local.Asset}\"";

				if (!data.TryGetValue(asset, out var item))
					data[asset] = item = new(asset, null, null, null, [], []);

				if (local.Merge)
					item.Includes.Add(local.File);
				else
					item.File = $"\"{local.File}\"";
			}

			foreach (var p in propz)
			{
				if (!data.TryGetValue(p.Path, out var item))
					data[p.Path] = item = new(p.Path, null, null, null, [], []);

				if (p.File != null)
					item.File = p.File;

				item.TypeArg = p.Prop.TypeArg;
			}

			ctx.AddSource("AssetHelper.Impl", new AssetRegisterTemplate(root, data.Values).TransformText());
		});
	}

	private static AssetMethod? GetAssetMethod(GeneratorAttributeSyntaxContext ctx, CancellationToken _)
	{
		if (ctx.TargetSymbol is not IMethodSymbol method || !method.IsCallable())
			return null;

		var arg = ctx.Attributes[0].ConstructorArguments[0];

		return new(method.AsCall(), arg.ToCSharpString());
	}

	private static LocalFile? FromLocalFile((AdditionalText, AnalyzerConfigOptionsProvider) pair, CancellationToken _)
	{
		var (text, opts) = pair;
		var meta = opts.GetOptions(text);
		var folder = opts.GlobalOptions.TryGetValue("build_property.ProjectDir", out var s) ? s : "";

		return
			meta.TryGetValue("build_metadata.AdditionalFiles.GameAssetLoad", out s) && s is not "" ?
			new(Polyfills.GetRelativePath(folder, text.Path).Replace('\\', '/'), s, false) :
			meta.TryGetValue("build_metadata.AdditionalFiles.GameAssetMerge", out s) && s is not "" ?
			new(Polyfills.GetRelativePath(folder, text.Path).Replace('\\', '/'), s, true) :
			null;
	}

	private static AssetProperty? CreateAssetProperty(GeneratorAttributeSyntaxContext ctx, CancellationToken cancel)
	{
		if (ctx.TargetSymbol is not IPropertySymbol prop || !prop.IsPartialDefinition)
			return null;

		if (prop.GetMethod is null || prop.SetMethod is not null || prop.IsIndexer)
			return null;

		if (ctx.Attributes[0].ConstructorArguments is not [var asset, ..] args)
			return null;

		var file = args.Length > 1 ? args[1].ToCSharpString() : "null";
		var name = asset.ToCSharpString();

		return new(prop.GetMeta((PropertyDeclarationSyntax)ctx.TargetNode), name, file);
	}

	record LocalFile(string File, string Asset, bool Merge);
	record AssetMethod(string Name, string Asset);
}
