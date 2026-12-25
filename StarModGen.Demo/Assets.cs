using StardewModdingAPI;
using StardewValley.GameData.Objects;
using StarModGen.Lib;

namespace StarModGen.Demo;

internal partial class Assets
{
	[Asset("/CustomObjects", "assets/CustomObjects.json")]
	public partial Dictionary<string, ObjectData> CustomObjects { get; }

	[AssetEdit("Data/Shops")]
	private void EditTest(IAssetData data)
	{
		// do stuff
	}

	[AssetLoad("/MyData")]
	private string LoadThing()
	{
		return "derp";
	}
}
