using StardewModdingAPI;
using StardewModdingAPI.Events;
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
		config = helper.ReadConfig<Config>();
		AssetHelper.Init(helper, Monitor);
		Assets = new();
		EventBus.Register(helper);

		helper.Events.GameLoop.GameLaunched += this.Launched;

		OnInit?.Invoke(this, new(Monitor, Helper));
		var cfg = new Config2();
		cfg.Register(Helper, ModManifest);
	}

	private void Launched(object? sender, GameLaunchedEventArgs e)
	{
		config.Register(Helper, ModManifest);
	}
}
