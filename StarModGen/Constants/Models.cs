using StarModGen.Helpers;

namespace StarModGen.Constants;

public partial class ConstantsTemplate(ProjectFlags flags, string rootname) : TemplateBase
{
	public ProjectFlags Flags => flags;
	public string Root => rootname;
}

public partial class HarmonyHelperTemplate(string rootname) : TemplateBase
{
	public string Root => rootname;
}