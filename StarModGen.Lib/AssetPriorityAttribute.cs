using System;
using System.Diagnostics;

namespace StarModGen.Lib;

/// <summary>Sets the load or edit priority of a loader or editor.</summary>
/// <remarks>Used with <see cref="AssetLoadAttribute"/> or <see cref="AssetEditAttribute"/>.</remarks>
[Conditional("STARMOD_ATTRS")]
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
public class AssetPriorityAttribute(string Priority) : Attribute;
