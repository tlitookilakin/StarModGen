using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using StarModGen.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace StarModGen.Events
{
	[Generator]
	public class Generator : IIncrementalGenerator
	{
		public void Initialize(IncrementalGeneratorInitializationContext ctx)
		{
			var root = ctx.SelectRootNamespace();

			IncrementalValuesProvider<Hook> hooks = ctx.SyntaxProvider.ForAttributeWithMetadataName(
				"StarModGen.Lib.ModEventAttribute",
				static (n, _) => n is VariableDeclaratorSyntax { Parent.Parent: EventFieldDeclarationSyntax } or EventDeclarationSyntax,
				GetModEvent
			)
			.Where(static h => h is not null)!;

			IncrementalValuesProvider<Handler> handles = ctx.SyntaxProvider.ForAttributeWithMetadataName(
				"StarModGen.Lib.ModEventAttribute",
				static (node, _) => node is MethodDeclarationSyntax,
				GetModHandler
			)
			.Where(static h => h is not null)!;

			ctx.RegisterSourceOutput(root, (ctx, root) => 
			{
				ctx.AddSource("EventBus", new BusStubTemplate(root).TransformText());
			});

			ctx.RegisterImplementationSourceOutput(root.Combine(hooks.Collect()).Combine(handles.Collect()), (ctx, v) => 
			{
				var ((root, hooks), handles) = v;

				var hookLookup = hooks.ToDictionary(h => h.type, h => h.hook);
				hookLookup[$"global::{root}StarModGen.HotReload.SourceChangedEventArgs"] = $"global::{root}StarModGen.HotReload.SourceChanged";
				hookLookup[$"global::{root}StarModGen.HotReload.FileChangedEventArgs"] = $"global::{root}StarModGen.HotReload.FileChanged";

				IEnumerable<string> hookups = handles
				.Select(
					h => TryMapEvent(h.type, hookLookup, root) is string hook ? $"{hook} += {h.handler};" : null
				)
				.Where(static h => h is not null)!;

				ctx.AddSource("EventBus.Impl", new EventBusTemplate(root, hookups).TransformText());
			});
		}

		private static Hook? GetModEvent(GeneratorAttributeSyntaxContext ctx, CancellationToken c)
		{
			if (ctx.TargetSymbol is not IEventSymbol { IsStatic: true } evt)
				return null;

			// Must be exactly System.EventHandler<T>
			if (evt.Type is not INamedTypeSymbol
				{
					Name: "EventHandler",
					Arity: 1,
					ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
				} handlerType
			)
				return null;

			return new(handlerType.TypeArguments[0].ToDisplayString(Utilities.TypeArgFormat), evt.ToDisplayString(Utilities.StaticCallFormat));
		}

		private static Handler? GetModHandler(GeneratorAttributeSyntaxContext ctx, CancellationToken c)
		{
			if (ctx.TargetSymbol is not IMethodSymbol method || !method.IsCallable() || !method.ReturnsVoid)
				return null;

			if (method.Parameters is not [{ RefKind: RefKind.None, Type.SpecialType: SpecialType.System_Object }, { RefKind: RefKind.None } argParam])
				return null;

			return new(argParam.Type.ToDisplayString(Utilities.TypeArgFormat), method.AsCall());
		}

		private static string? TryMapEvent(string type, Dictionary<string, string> lookup, string root)
		{
			return type switch
			{
				"global::StardewModdingAPI.Events.AssetRequestedEventArgs" => "Helper.Events.Content.AssetRequested",
				"global::StardewModdingAPI.Events.AssetsInvalidatedEventArgs" => "Helper.Events.Content.AssetsInvalidated",
				"global::StardewModdingAPI.Events.AssetReadyEventArgs" => "Helper.Events.Content.AssetReady",
				"global::StardewModdingAPI.Events.LocaleChangedEventArgs" => "Helper.Events.Content.LocaleChanged",
				"global::StardewModdingAPI.Events.MenuChangedEventArgs" => "Helper.Events.Display.MenuChanged",
				"global::StardewModdingAPI.Events.RenderingStepEventArgs" => "Helper.Events.Display.RenderingStep",
				"global::StardewModdingAPI.Events.RenderedStepEventArgs" => "Helper.Events.Display.RenderedStep",
				"global::StardewModdingAPI.Events.RenderingEventArgs" => "Helper.Events.Display.Rendering",
				"global::StardewModdingAPI.Events.RenderedEventArgs" => "Helper.Events.Display.Rendered",
				"global::StardewModdingAPI.Events.RenderingWorldEventArgs" => "Helper.Events.Display.RenderingWorld",
				"global::StardewModdingAPI.Events.RenderedWorldEventArgs" => "Helper.Events.Display.RenderedWorld",
				"global::StardewModdingAPI.Events.RenderingActiveMenuEventArgs" => "Helper.Events.Display.RenderingActiveMenu",
				"global::StardewModdingAPI.Events.RenderedActiveMenuEventArgs" => "Helper.Events.Display.RenderedActiveMenu",
				"global::StardewModdingAPI.Events.RenderingHudEventArgs" => "Helper.Events.Display.RenderingHud",
				"global::StardewModdingAPI.Events.RenderedHudEventArgs" => "Helper.Events.Display.RenderedHud",
				"global::StardewModdingAPI.Events.WindowResizedEventArgs" => "Helper.Events.Display.WindowResized",
				"global::StardewModdingAPI.Events.GameLaunchedEventArgs" => "Helper.Events.GameLoop.GameLaunched",
				"global::StardewModdingAPI.Events.UpdateTickingEventArgs" => "Helper.Events.GameLoop.UpdateTicking",
				"global::StardewModdingAPI.Events.UpdateTickedEventArgs" => "Helper.Events.GameLoop.UpdateTicked",
				"global::StardewModdingAPI.Events.OneSecondUpdateTickingEventArgs" => "Helper.Events.GameLoop.OneSecondUpdateTicking",
				"global::StardewModdingAPI.Events.OneSecondUpdateTickedEventArgs" => "Helper.Events.GameLoop.OneSecondUpdateTicked",
				"global::StardewModdingAPI.Events.SaveCreatingEventArgs" => "Helper.Events.GameLoop.SaveCreating",
				"global::StardewModdingAPI.Events.SaveCreatedEventArgs" => "Helper.Events.GameLoop.SaveCreated",
				"global::StardewModdingAPI.Events.SavingEventArgs" => "Helper.Events.GameLoop.Saving",
				"global::StardewModdingAPI.Events.SavedEventArgs" => "Helper.Events.GameLoop.Saved",
				"global::StardewModdingAPI.Events.SaveLoadedEventArgs" => "Helper.Events.GameLoop.SaveLoaded",
				"global::StardewModdingAPI.Events.DayStartedEventArgs" => "Helper.Events.GameLoop.DayStarted",
				"global::StardewModdingAPI.Events.DayEndingEventArgs" => "Helper.Events.GameLoop.DayEnding",
				"global::StardewModdingAPI.Events.TimeChangedEventArgs" => "Helper.Events.GameLoop.TimeChanged",
				"global::StardewModdingAPI.Events.ReturnedToTitleEventArgs" => "Helper.Events.GameLoop.ReturnedToTitle",
				"global::StardewModdingAPI.Events.ButtonsChangedEventArgs" => "Helper.Events.Input.ButtonsChanged",
				"global::StardewModdingAPI.Events.ButtonPressedEventArgs" => "Helper.Events.Input.ButtonPressed",
				"global::StardewModdingAPI.Events.ButtonReleasedEventArgs" => "Helper.Events.Input.ButtonReleased",
				"global::StardewModdingAPI.Events.CursorMovedEventArgs" => "Helper.Events.Input.CursorMoved",
				"global::StardewModdingAPI.Events.MouseWheelScrolledEventArgs" => "Helper.Events.Input.MouseWheelScrolled",
				"global::StardewModdingAPI.Events.PeerContextReceivedEventArgs" => "Helper.Events.Multiplayer.PeerContextReceived",
				"global::StardewModdingAPI.Events.PeerConnectedEventArgs" => "Helper.Events.Multiplayer.PeerConnected",
				"global::StardewModdingAPI.Events.ModMessageReceivedEventArgs" => "Helper.Events.Multiplayer.ModMessageReceived",
				"global::StardewModdingAPI.Events.PeerDisconnectedEventArgs" => "Helper.Events.Multiplayer.PeerDisconnected",
				"global::StardewModdingAPI.Events.InventoryChangedEventArgs" => "Helper.Events.Player.InventoryChanged",
				"global::StardewModdingAPI.Events.LevelChangedEventArgs" => "Helper.Events.Player.LevelChanged",
				"global::StardewModdingAPI.Events.WarpedEventArgs" => "Helper.Events.Player.Warped",
				"global::StardewModdingAPI.Events.LoadStageChangedEventArgs" => "Helper.Events.Specialized.LoadStageChanged",
				"global::StardewModdingAPI.Events.UnvalidatedUpdateTickingEventArgs" => "Helper.Events.Specialized.UnvalidatedUpdateTicking",
				"global::StardewModdingAPI.Events.UnvalidatedUpdateTickedEventArgs" => "Helper.Events.Specialized.UnvalidatedUpdateTicked",
				"global::StardewModdingAPI.Events.LocationListChangedEventArgs" => "Helper.Events.World.LocationListChanged",
				"global::StardewModdingAPI.Events.BuildingListChangedEventArgs" => "Helper.Events.World.BuildingListChanged",
				"global::StardewModdingAPI.Events.DebrisListChangedEventArgs" => "Helper.Events.World.DebrisListChanged",
				"global::StardewModdingAPI.Events.LargeTerrainFeatureListChangedEventArgs" => "Helper.Events.World.LargeTerrainFeatureListChanged",
				"global::StardewModdingAPI.Events.NpcListChangedEventArgs" => "Helper.Events.World.NpcListChanged",
				"global::StardewModdingAPI.Events.ObjectListChangedEventArgs" => "Helper.Events.World.ObjectListChanged",
				"global::StardewModdingAPI.Events.ChestInventoryChangedEventArgs" => "Helper.Events.World.ChestInventoryChanged",
				"global::StardewModdingAPI.Events.TerrainFeatureListChangedEventArgs" => "Helper.Events.World.TerrainFeatureListChanged",
				"global::StardewModdingAPI.Events.FurnitureListChangedEventArgs" => "Helper.Events.World.FurnitureListChanged",
				string v when lookup.TryGetValue(v, out var hook) => hook,
				_ => null
			};
		}
	}
}
