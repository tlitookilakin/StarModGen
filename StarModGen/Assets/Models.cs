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
	string? File
);

public class AssetData(
	string path, 
	string? file,
	string? typeArg,
	string? loader,
	List<string> includes,
	List<string> edits
)
{
	public string Path { get; set; } = path;
	public string? File { get; set; } = file;
	public string? TypeArg { get; set; } = typeArg;
	public string? Loader { get; set; } = loader;
	public List<string> Includes => includes;
	public List<string> Edits => edits;

	public string GetLoaderString()
		=> Loader != null ? $"new Loader.FromMethod({Loader})" : 
		File != null ? $"new Loader.FromFile({File}, GetNameOf({Path}))"
		: "null";

	public string GetEditString()
	{
		var calls = includes.Select(i => $"CreateInclude(\"{i}\", {Path})").Concat(edits);
		var s = string.Join(" + ", calls);
		return s is "" ? "null" : s;
	}
}