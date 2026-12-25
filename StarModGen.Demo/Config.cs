using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StarModGen.Lib;

namespace StarModGen.Demo
{
	[Config]
	public partial class Config
	{
		public enum Styles { Checkered, Striped, Plain, Spotted }

		public string ThingName { get; set; } = "Name";

		[ConfigRange(Min = 0)]
		[ConfigPage("Pricing")]
		public int ThingPrice { get; set; } = 0;

		[ConfigRange(Min = 1f, Step = .1f, Max = 5f)]
		public float StackMultiplier { get; set; } = 1f;

		public Styles ThingStyle { get; set; } = Styles.Checkered;

		public Keybind FunnyButton { get; set; } = new(SButton.F12);

		public KeybindList OtherButton { get; set; } = KeybindList.Parse("Ctrl+R");
	}
}
