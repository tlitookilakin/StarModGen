using StarModGen.Helpers;
using System.Collections.Generic;
using System.Linq;

namespace StarModGen.Config;

public partial class ConfigStubTemplate(TypeData type, string rootname)
{
	public TypeData Type => type;
	public string Root => rootname;
}

public partial class ConfigTemplate(TypeData type, string rootname, IEnumerable<IGrouping<string?, ConfigProperty>> pages, IEnumerable<string> imports)
{
	public TypeData Type => type;
	public IEnumerable<IGrouping<string?, ConfigProperty>> Pages => pages;
	public IEnumerable<string> Imports => imports;
	public string Root => rootname;
}

partial class GmcmTemplate(string rootname)
{
	string Root => rootname;
}

public enum ConfigValueType { None, String, Int, Float, Bool, Enum, Keybind, KeybindList }

public record ConfigProperty(
	PropertyData Property,
	ConfigValueType ValueType,
	string Value,
	string? Min,
	string? Step,
	string? Max,
	string? Page,
	string? EnumNamespace,
	string? EnumTypeName
);
