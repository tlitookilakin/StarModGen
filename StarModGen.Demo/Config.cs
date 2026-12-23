using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StarModGen.Lib;

namespace StarModGen.Demo
{
	[Config(false)]
	public partial class Config
	{
		public enum Styles { Checkered, Striped, Plain, Spotted }

		[ConfigValue("Name")]
		public string ThingName { get; set; }

		[ConfigRange(Min = 0)]
		[ConfigValue(0, "Pricing")]
		public int ThingPrice { get; set; } = 0;

		[ConfigValue(1f)]
		[ConfigRange(Min = 1f, Step = .1f, Max = 5f)]
		public partial float StackMultiplier { get; set; }

		[ConfigValue(Styles.Checkered)]
		public Styles ThingStyle { get; set; }

		[ConfigValue(SButton.F21)]
		public Keybind FunnyButton { get; set; }

		[ConfigValue("Ctrl+R")]
		public KeybindList OtherButton { get; set; }
	}
}
