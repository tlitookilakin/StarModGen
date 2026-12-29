using System;
using System.Diagnostics;

namespace StarModGen.Lib;

/// <summary> Defines which page an option appears on </summary>
[Conditional("STARMOD_ATTRS")]
[AttributeUsage(AttributeTargets.Property)]
public class ConfigPageAttribute(string Page) : Attribute;
