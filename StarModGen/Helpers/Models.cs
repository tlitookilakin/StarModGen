namespace StarModGen.Helpers;

public record PropertyData(
	string? Namespace,
	TypeData ContainingType,
	string Modifiers,
	string Type,
	string TypeArg,
	string Name
);

public record TypeData(
	string? Namespace,
	string Name,
	string FullName,
	string HintName
);