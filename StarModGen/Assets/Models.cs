using StarModGen.Helpers;
using System.Collections.Generic;
using System.Linq;

namespace StarModGen.Assets;

public partial class PropertyTemplate(TypeData type, IEnumerable<AssetProperty> properties, string rootname)
{
	public TypeData Type => type;
	public IEnumerable<AssetProperty> Properties => properties;
	public string Root => rootname;
}

public partial class AssetHelperTemplate(string rootname)
{
	public string Root => rootname;
}

public partial class AssetRegisterTemplate(string rootname, IEnumerable<AssetData> assets)
{
	public string Root => rootname;
	public IEnumerable<AssetData> Assets => assets;
}

public partial class HotReloadTemplate(string rootname)
{
	public string Root => rootname;
}

public sealed record AssetProperty(
	PropertyData Prop,
	string Path,
	string? File,
	string? Priority
);

public class AssetData(
	string path, 
	string? file,
	string? typeArg,
	string? loader,
	List<KeyValuePair<string, string>> includes,
	List<KeyValuePair<string, string>> edits,
	string? priority
)
{
	public string Path { get; set; } = path;
	public string? File { get; set; } = file;
	public string? TypeArg { get; set; } = typeArg;
	public string? Loader { get; set; } = loader;
	public List<KeyValuePair<string, string>> Includes => includes;
	public List<KeyValuePair<string, string>> Edits => edits;
	public string? Priority { get; set; } = priority;

	public string GetLoaderString()
		=> Loader != null ? $"new Loader.FromMethod({Loader}) {(Priority != null ? "{LoadPriority = " + Priority + "}" : "")}" : 
		File != null ? $"new Loader.FromFile({File}, GetNameOf({Path})) {(Priority != null ? "{LoadPriority = " + Priority + "}" : "")}"
		: "null";

	public string GetEditString()
	{
		var calls = includes
			.Select(i => new KeyValuePair<string, string>($"CreateInclude(\"{i.Key}\", {Path})", i.Value))
			.Concat(edits)
			.Select(c => $"({c.Key}, {c.Value})");

		var s = $"[{string.Join(", ", calls)}]";
		return s is "" ? "null" : s;
	}
}