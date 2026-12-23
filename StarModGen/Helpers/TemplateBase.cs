using System;
using System.Globalization;
using System.Text;

namespace StarModGen.Helpers;

public abstract class TemplateBase
{
	public StringBuilder GenerationEnvironment { get; } = new();
	public ToStringInstanceHelper ToStringHelper { get; } = new();

	public abstract string TransformText();

	public void Write(string text) => GenerationEnvironment.Append(text);

	public sealed class ToStringInstanceHelper
	{
		public string ToStringWithCulture(object? obj) => obj switch
		{
			null => "",
			IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
			_ => obj.ToString() ?? "",
		};
	}
}
