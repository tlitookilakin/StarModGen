using Microsoft.CodeAnalysis;
using StarModGen.Helpers;
using System;

namespace StarModGen.Constants;

[Generator]
public class Generator : IIncrementalGenerator
{
	public void Initialize(IncrementalGeneratorInitializationContext ctx)
	{
		var flags = ctx.AnalyzerConfigOptionsProvider.Select(
			static (cfg, cancel) => new ProjectFlags(
				cfg.GlobalOptions.TryGetValue("build_property.UniqueId", out var v) ? v : "",
				cfg.GlobalOptions.TryGetValue("build_property.EnableHarmony", out v) && v.Equals("true", StringComparison.OrdinalIgnoreCase),
				cfg.GlobalOptions.TryGetValue("build_property.ProjectDir", out v) ? v.Replace("\\", "\\\\") : ""
			)
		);

		var root = ctx.SelectRootNamespace();

		ctx.RegisterSourceOutput(flags.Combine(root), static (ctx, cfg) =>
		{
			var (flags, root) = cfg;
			ctx.AddSource("Constants", new ConstantsTemplate(flags, root).TransformText());
			if (flags.EnableHarmony)
				ctx.AddSource("HarmonyHelper", new HarmonyHelperTemplate(root).TransformText());
		});
	}
}

public record ProjectFlags(string ModId, bool EnableHarmony, string SourcePath);
