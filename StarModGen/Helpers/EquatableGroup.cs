using System;

namespace StarModGen.Helpers;

public sealed record EquatableGroup<TK, TV>(TK Key, EquatableArray<TV> Values) where TV : IEquatable<TV>;
