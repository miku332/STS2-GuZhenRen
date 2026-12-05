using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa;

[RegisterSharedEvent]
public sealed class LangYaBlessedLand : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://GuZhenRen/images/events/LangYaBlessedLand.png");

    public override bool IsAllowed(IRunState runState) => LangYaEncounter.CanEnterPool(runState);

    protected override Task BeforeEventStarted(bool isPreFinished)
    {
        var state = InheritanceProgress.Get(Owner!);
        state.LangYaEncountered = true;
        if (state.Route == InheritanceRoute.None)
            state.OfferedAtFloor = Owner!.RunState.TotalFloor;
        return Task.CompletedTask;
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var hasRecipe = InheritanceOffer.Available(Owner!).Length > 0;
        var exchange = LangYaGuExchange.EventOption(Owner!);
        if (!hasRecipe && !exchange.IsEnabled)
            return [new EventOption(this, Leave, InitialOptionKey("LEAVE"))];
        return
        [
            new EventOption(this, hasRecipe ? ChooseInheritance : null, InitialOptionKey("RECIPE")),
            new EventOption(this, exchange.IsEnabled ? Exchange : null, InitialOptionKey("EXCHANGE"))
        ];
    }

    private async Task ChooseInheritance()
    {
        await InheritanceRestSite.OpenInheritance(Owner!);
        var state = InheritanceProgress.Get(Owner!);
        if (state.Route == InheritanceRoute.None)
        {
            RestoreOptions();
            return;
        }

        if (state.PurchasePending && InheritanceOffer.Selected(state) is { Core: { } core } offer)
        {
            var canAfford = Owner!.Gold >= InheritanceRestSite.CorePrice;
            var description = L10NLookup($"{Id.Entry}.pages.CORE.description");
            description.Add("Core", core.Title);
            SetEventState(description,
            [
                new EventOption(this, canAfford ? () => BuyCore(offer) : null,
                    ModOptionKey("CORE", canAfford ? "BUY" : "BUY_NO_FUNDS")),
                new EventOption(this, FinishInheritance, ModOptionKey("CORE", "LEAVE"))
            ]);
            return;
        }
        await FinishInheritance();
    }

    private async Task BuyCore(InheritanceOffer offer)
    {
        await InheritanceRestSite.BuyEventCore(Owner!, offer);
        await FinishInheritance();
    }

    private Task FinishInheritance()
    {
        InheritanceProgress.Get(Owner!).PurchasePending = false;
        return Finish("RECIPE");
    }

    private async Task Exchange()
    {
        await LangYaGuExchange.EventOption(Owner!).OnSelect();
        if (InheritanceProgress.Get(Owner!).Route == InheritanceRoute.Exchange)
            await Finish("EXCHANGE");
        else
            RestoreOptions();
    }

    private Task Leave() => Finish("LEAVE");

    private Task Finish(string page)
    {
        SetEventFinished(L10NLookup($"{Id.Entry}.pages.{page}.description"));
        return Task.CompletedTask;
    }

    private void RestoreOptions() => SetEventState(L10NLookup($"{Id.Entry}.pages.INITIAL.description"), GenerateInitialOptions());
}

[HarmonyPatch]
internal static class LangYaEncounter
{
    internal static readonly bool UseEvent = true;
#if LANG_YA_FORCE_ENCOUNTER
    private static readonly bool ForceFirstActTwoUnknown = true;
#else
    private static readonly bool ForceFirstActTwoUnknown = false;
#endif

    internal static bool CanAppear(IRunState run) => UseEvent && run.Players is [var player]
        && InheritanceProgress.IsStoryWindow(player)
        && InheritanceProgress.Get(player) is { Route: InheritanceRoute.None, LangYaEncountered: false };

    internal static bool CanEnterPool(IRunState run) => !ForceFirstActTwoUnknown && CanAppear(run);

    internal static bool IsCurrent(Player player) => player.RunState.CurrentRoom is EventRoom room
        && room.CanonicalEvent is LangYaBlessedLand;

    private static string Location(RunState run, MapCoord coord) => $"{run.CurrentActIndex}/{coord.col}/{coord.row}";

    private static bool ShouldForce(MapPointType pointType)
    {
        if (pointType != MapPointType.Unknown
            || RunManager.Instance.DebugOnlyGetState() is not { CurrentActIndex: 1, CurrentMapCoord: { } coord } run
            || !CanAppear(run))
            return false;
        var state = InheritanceProgress.Get(run.Players[0]);
        return state.ForcedEncounterLocation is { } location
            ? location == Location(run, coord)
            : ForceFirstActTwoUnknown && state.ForcedEncounterFloor == run.TotalFloor;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(RunManager), "EnterMapCoordInternal")]
    private static void ReserveBeforeEntrySave(RunManager __instance, MapCoord coord, bool saveGame)
    {
        // The game writes its entry save before rolling the room and creating the event.
        if (ForceFirstActTwoUnknown && saveGame
            && __instance.DebugOnlyGetState() is { CurrentActIndex: 1, CurrentMapPoint.PointType: MapPointType.Unknown } run
            && CanAppear(run))
            InheritanceProgress.Get(run.Players[0]).ForcedEncounterLocation ??= Location(run, coord);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(RunManager), "RollRoomTypeFor")]
    private static bool ForceEventType(MapPointType pointType, ref RoomType __result)
    {
        if (!ShouldForce(pointType))
            return true;
        __result = RoomType.Event;
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(RunManager), "CreateRoom")]
    private static void UseLangYaEvent(RoomType roomType, MapPointType mapPointType, ref AbstractModel? model)
    {
        if (roomType == RoomType.Event && model is null && ShouldForce(mapPointType))
            model = ModelDb.Event<LangYaBlessedLand>();
    }
}
