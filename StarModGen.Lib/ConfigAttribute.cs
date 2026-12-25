using System;
using System.Diagnostics;

#pragma warning disable CS9113
namespace StarModGen.Lib
{
	/// <summary>Marks a class as a config.</summary>
	[Conditional("STARMOD_ATTRS")]
	[AttributeUsage(AttributeTargets.Class)]
	public class ConfigAttribute() : Attribute;
}
