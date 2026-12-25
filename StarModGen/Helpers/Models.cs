namespace StarModGen.Helpers;

public record PropertyData(
	string? Namespace,
	TypeData ContainingType,
	string Modifiers,
	string Type,
	string TypeArg,
	string Name,
	bool IsStatic
);

public record TypeData(
	string? Namespace,
	string Name,
	string FullName,
	string HintName
);