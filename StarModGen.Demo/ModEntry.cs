using StardewModdingAPI;
using StarModGen.Demo.StarModGen;
using StarModGen.Lib;

namespace StarModGen.Demo;
public class ModEntry : Mod
{
	internal static Assets Assets = null!;
	internal static Config config = null!;

	[ModEvent]
	internal static event EventHandler<InitEventArgs>? OnInit;

	public override void Entry(IModHelper helper)
	{
		EventBus.Register(helper);

		Assets = new();

		config = helper.ReadConfig<Config>();
		config.Register(helper, ModManifest);

		OnInit?.Invoke(this, new(Monitor, Helper));
	}
}
