using System;

namespace StarModGen.Lib;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
public class AssetPriorityAttribute(string Priority) : Attribute;
