using Newtonsoft.Json.Linq;

namespace StarModGen.Demo;

// TODO hot reload
public static partial class AssetHelperImpl
{
	private static global::StardewModdingAPI.IModHelper Helper = null!;
	private static readonly global::System.Reflection.MethodInfo includeMethod = typeof(global::StarModGen.Demo.AssetHelperImpl).GetMethod(nameof(Include), global::System.Reflection.BindingFlags.Static | global::System.Reflection.BindingFlags.NonPublic)!;

	private static readonly global::System.Collections.Generic.Dictionary<global::StardewModdingAPI.IAssetName, IValueHolder> valueHolders = [];
	private static readonly global::System.Collections.Generic.Dictionary<string, global::System.Collections.Generic.List<global::StardewModdingAPI.IAssetName>> assetsToReload = [];
	private static readonly global::System.Collections.Generic.Dictionary<global::StardewModdingAPI.IAssetName, global::System.Action<global::StardewModdingAPI.IAssetData>> assetEditors = [];
	private static readonly global::System.Collections.Generic.Dictionary<global::StardewModdingAPI.IAssetName, Loader> assetLoaders = [];
	private static readonly global::System.Collections.Generic.Dictionary<string, global::Newtonsoft.Json.Linq.JToken> rawFileCache = [];

	internal static void Init(global::StardewModdingAPI.IModHelper helper)
	{
		Helper = helper;
		helper.Events.Content.AssetRequested += AssetRequested;
		helper.Events.Content.AssetsInvalidated += AssetInvalidated;

		AddAsset(LANG_PATH, loader: LoadStrings);
		RegisterAssets();
	}

	public static IAssetValue<T> GetAsset<T>(string path) where T : class
	{
		return (IAssetValue<T>)valueHolders[GetNameOf(path)];
	}

	public static global::StardewModdingAPI.IAssetName GetNameOf(string path)
	{
		if (path.Length != 0 && path[0] is '/')
			path = "Mods/" + MOD_ID + path;

		return Helper.GameContent.ParseAssetName(path);
	}

	public static void FileChanged(string path)
	{
		path = global::StardewModdingAPI.Utilities.PathUtilities.NormalizePath(path);
		rawFileCache.Remove(path);

		if (assetsToReload.TryGetValue(path, out var assets))
			foreach (var asset in assets)
				Helper.GameContent.InvalidateCache(asset);
	}

	public interface IAssetValue<T> where T : class
	{
		public T Value { get; }

		public void Invalidate();
	}

	static partial void RegisterAssets();

	private static void AssetInvalidated(object? sender, global::StardewModdingAPI.Events.AssetsInvalidatedEventArgs e)
	{
		foreach (var name in e.NamesWithoutLocale)
			if (valueHolders.TryGetValue(name, out var holder))
				holder.Reset();
	}

	private static void AssetRequested(object? sender, global::StardewModdingAPI.Events.AssetRequestedEventArgs e)
	{
		if (assetLoaders.TryGetValue(e.NameWithoutLocale, out var loader))
			e.LoadFrom(() => loader.Load(e.DataType), loader.LoadPriority);

		if (assetEditors.TryGetValue(e.NameWithoutLocale, out var editor))
			e.Edit(editor);
	}

	private static global::System.Collections.Generic.Dictionary<string, string> LoadStrings()
	{
		return Helper.Translation.GetTranslations().ToDictionary(static t => t.Key, static t => t.ToString());
	}

	private static global::StardewModdingAPI.IAssetName AddAsset<T>(string path, string? file = null, global::System.Func<object>? loader = null, global::System.Action<global::StardewModdingAPI.IAssetData>? edit = null) where T : class
	{
		var name = AddAsset(path, file, loader, edit);
		valueHolders[name] = new ValueHolder<T>(name);
		return name;
	}

	private static global::StardewModdingAPI.IAssetName AddAsset(string path, string? file = null, global::System.Func<object>? loader = null, global::System.Action<global::StardewModdingAPI.IAssetData>? edit = null)
	{
		var name = GetNameOf(path);

		if (edit != null)
			assetEditors[name] = edit;

		if (loader != null)
			assetLoaders[name] = new Loader.FromMethod(loader);
		else if (file != null)
			assetLoaders[name] = new Loader.FromFile(file, name);

		return name;
	}

	private static global::System.Action<global::StardewModdingAPI.IAssetData> CreateInclude(string from, string to)
	{
		var toName = GetNameOf(to);
		from = global::StardewModdingAPI.Utilities.PathUtilities.NormalizePath(from);
		if (assetsToReload.TryGetValue(from, out var assets))
			assets.Add(toName);

		return includeMethod.CreateDelegate<global::System.Action<global::StardewModdingAPI.IAssetData>>(from);
	}

	private static void Include(string from, global::StardewModdingAPI.IAssetData asset)
	{
		if (!rawFileCache.TryGetValue(from, out var raw))
			rawFileCache[from] = raw = Interpolate(Helper.ModContent.Load<global::Newtonsoft.Json.Linq.JToken>(from));

		object? parsed;
		try
		{
			parsed = raw.ToObject(asset.DataType);
		}
		catch (global::System.Exception e)
		{
			throw new global::System.InvalidOperationException(
				$"Failed to include file {from}! Json could not be converted to expected data type: {asset.DataType}",
				e
			);
		}

		if (asset.Data is global::System.Collections.IList toList && parsed is global::System.Collections.IList fromList)
		{
			foreach (var item in fromList)
				toList.Add(item);
		}
		else if (asset.Data is global::System.Collections.IDictionary toDict && parsed is global::System.Collections.IDictionary fromDict)
		{
			foreach (var key in fromDict.Keys)
				toDict.Add(key, fromDict[key]);
		}
		else
		{
			throw new global::System.InvalidOperationException($"Failed to include file {from}! Unsupported data type: {asset.DataType}");
		}
	}

	private static global::Newtonsoft.Json.Linq.JToken Interpolate(global::Newtonsoft.Json.Linq.JToken raw)
	{
		switch (raw.Type)
		{
			case global::Newtonsoft.Json.Linq.JTokenType.Array:
				var arr = (global::Newtonsoft.Json.Linq.JArray)raw;
				for (int i = 0; i < arr.Count; i++)
					arr[i] = Interpolate(arr[i]);
				break;

			case global::Newtonsoft.Json.Linq.JTokenType.Object:
				var obj = (global::Newtonsoft.Json.Linq.JObject)raw;
				foreach (var (key, value) in obj)
					if (key != null && value != null)
						obj[key.Replace("{{ModId}}", MOD_ID, global::System.StringComparison.OrdinalIgnoreCase)] = Interpolate(value);
				break;

			case global::Newtonsoft.Json.Linq.JTokenType.String:
				return global::Newtonsoft.Json.Linq.JValue.CreateString(raw.Value<string>()!
					.Replace("{{ModId}}", MOD_ID, global::System.StringComparison.OrdinalIgnoreCase)
					.Replace("{{Strings}}", LANG_PATH.Replace('/', '\\'), global::System.StringComparison.OrdinalIgnoreCase)
				);
		}

		return raw;
	}

	private static global::Microsoft.Xna.Framework.Graphics.Effect LoadEffect(string file, global::System.Reflection.Assembly? asm = null)
	{
		asm ??= global::System.Reflection.Assembly.GetExecutingAssembly();
		var asmName = asm.GetName().Name;

		using global::System.IO.Stream stream =
#if DEBUG
		global::System.IO.File.OpenRead(global::System.IO.Path.Join(SOURCE_FOLDER, path));
#else
		asm.GetManifestResourceStream(asmName + '.' + file.Replace('/', '.').Replace('\\', '.'))!;
#endif

		using var reader = new global::System.IO.BinaryReader(stream);
		return new(global::StardewValley.Game1.graphics.GraphicsDevice, reader.ReadBytes((int)stream.Length));
	}

	private interface IValueHolder
	{
		public void Reset();
		public void Invalidate();
	}

	private class ValueHolder<T>(global::StardewModdingAPI.IAssetName name) :
		IValueHolder,
		IAssetValue<T> where T : class
	{
		private T? value;
		public T Value
			=> value ??= Helper.GameContent.Load<T>(name);

		public void Invalidate()
		{
			Helper.GameContent.InvalidateCache(name);
		}

		public void Reset()
		{
			value = null;
		}
	}

	private abstract class Loader
	{
		public abstract object Load(global::System.Type dataType);

		public global::StardewModdingAPI.Events.AssetLoadPriority LoadPriority { get; init; }

		public sealed class FromMethod(global::System.Func<object> factory) : Loader
		{
			public override object Load(global::System.Type dataType)
			{
				return factory();
			}
		}

		public sealed class FromFile : Loader
		{
			private readonly string file;

			public FromFile(string which, global::StardewModdingAPI.IAssetName name)
			{
				which = global::StardewModdingAPI.Utilities.PathUtilities.NormalizePath(which);
				file = which;
				if (assetsToReload.TryGetValue(which, out var names))
					names.Add(name);
				else
					assetsToReload[which] = [name];
			}

			public override object Load(global::System.Type dataType)
			{
				if (dataType == typeof(global::Microsoft.Xna.Framework.Graphics.Effect))
					return LoadEffect(file);

				if (dataType == typeof(global::StardewModdingAPI.IRawTextureData))
					return Helper.ModContent.Load<global::StardewModdingAPI.IRawTextureData>(file);

				if (dataType == typeof(global::Microsoft.Xna.Framework.Graphics.Texture2D))
					return Helper.ModContent.Load<global::Microsoft.Xna.Framework.Graphics.Texture2D>(file);

				if (dataType == typeof(global::xTile.Map))
					return Helper.ModContent.Load<global::xTile.Map>(file);

				if (!rawFileCache.TryGetValue(file, out var raw))
					rawFileCache[file] = raw = Interpolate(Helper.ModContent.Load<global::Newtonsoft.Json.Linq.JToken>(file));

				return raw.ToObject(dataType)!;
			}
		}
	}
}
