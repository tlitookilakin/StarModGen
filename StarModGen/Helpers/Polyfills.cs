using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace StarModGen.Helpers;

internal class Polyfills
{
	public static string GetRelativePath(string relativeTo, string path)
	{
#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP2_0_OR_GREATER
        return Path.GetRelativePath(relativeTo, path);
#else
		if (relativeTo is null) throw new ArgumentNullException(nameof(relativeTo));
		if (path is null) throw new ArgumentNullException(nameof(path));
		if (relativeTo.Length == 0) throw new ArgumentException("The path is empty.", nameof(relativeTo));
		if (path.Length == 0) throw new ArgumentException("The path is empty.", nameof(path));

		relativeTo = Path.GetFullPath(relativeTo);
		path = Path.GetFullPath(path);

		var comparison = IsCaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

		// Different roots (other drive, UNC share): no relative path exists
		var fromRoot = Path.GetPathRoot(relativeTo) ?? "";
		var toRoot = Path.GetPathRoot(path) ?? "";
		if (!string.Equals(fromRoot, toRoot, comparison))
			return path;

		var fromParts = Split(relativeTo.Substring(fromRoot.Length));
		var toParts = Split(path.Substring(toRoot.Length));

		var common = 0;
		while (common < fromParts.Length && common < toParts.Length &&
			   string.Equals(fromParts[common], toParts[common], comparison))
		{
			common++;
		}

		var sb = new StringBuilder();
		for (var i = common; i < fromParts.Length; i++)
			Append(sb, "..");
		for (var i = common; i < toParts.Length; i++)
			Append(sb, toParts[i]);

		if (sb.Length == 0)
			return ".";

		// Like the real API, keep a trailing separator from 'path'
		if (EndsWithSeparator(path))
			sb.Append(Path.DirectorySeparatorChar);

		return sb.ToString();
#endif
	}

#if !(NETSTANDARD2_1_OR_GREATER || NETCOREAPP2_0_OR_GREATER)
	// Same assumption as .NET: Windows and macOS are case-insensitive, everything else is case-sensitive
	private static readonly bool IsCaseSensitive =
		!(RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX));

	private static readonly char[] Separators = { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };

	private static string[] Split(string path) =>
		path.Split(Separators, StringSplitOptions.RemoveEmptyEntries);

	private static bool EndsWithSeparator(string path) =>
		path.Length > 0 && Array.IndexOf(Separators, path[path.Length - 1]) >= 0;

	private static void Append(StringBuilder sb, string part)
	{
		if (sb.Length > 0) sb.Append(Path.DirectorySeparatorChar);
		sb.Append(part);
	}
#endif
}

