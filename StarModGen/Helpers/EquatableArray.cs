using System;
using System.Collections;
using System.Collections.Generic;

namespace StarModGen.Helpers;

public readonly struct EquatableArray<T>(T[] items) : IEquatable<EquatableArray<T>>, IEnumerable<T>
	where T : IEquatable<T>
{
	private readonly T[]? _items = items;

	public int Length => _items?.Length ?? 0;
	public T this[int i] => _items![i];

	public bool Equals(EquatableArray<T> other)
	{
		var a = _items ?? [];
		var b = other._items ?? [];
		if (a.Length != b.Length) return false;
		for (int i = 0; i < a.Length; i++)
			if (!a[i].Equals(b[i])) return false;
		return true;
	}

	public override bool Equals(object? obj) => obj is EquatableArray<T> o && Equals(o);

	public override int GetHashCode()
	{
		unchecked
		{
			int hash = 17;
			foreach (var item in _items ?? [])
				hash = hash * 31 + (item?.GetHashCode() ?? 0);
			return hash;
		}
	}

	public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(_items ?? [])).GetEnumerator();
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
