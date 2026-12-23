using System;

namespace StarModGen.Lib;

[AttributeUsage(AttributeTargets.Property)]
public class ConfigPageAttribute(string Page) : Attribute;
