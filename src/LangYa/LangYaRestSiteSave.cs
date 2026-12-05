using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace GuZhenRen.LangYa;

internal static class LangYaRestSiteSave
{
    private static readonly HashSet<RestSiteRoom> Saving = [];

    private static string? Location(Player player) => player.RunState.CurrentMapCoord is { } coord
        ? $"{player.RunState.CurrentActIndex}/{coord.col}/{coord.row}" : null;

    internal static bool IsCompleted(Player player) => Location(player) is { } location
        && InheritanceProgress.Get(player).CompletedRestSiteLocation == location;

    private static bool IsManaged(Player player)
    {
        if (!InheritanceProgress.IsStoryWindow(player))
            return false;
        var state = InheritanceProgress.Get(player);
        return state.OfferedAtFloor == player.RunState.TotalFloor || state.Route == InheritanceRoute.Exchange
            || RouteCards.ForSelection(state) is not null;
    }

    private static Player? ManagedPlayer(RunManager manager) =>
        manager.DebugOnlyGetState() is { CurrentRoom: RestSiteRoom, Players.Count: 1 } run
            && (IsCompleted(run.Players[0]) || IsManaged(run.Players[0])) ? run.Players[0] : null;

    // The game saves before entering a map room. Keep that checkpoint until Proceed.
    [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveRun), typeof(AbstractRoom), typeof(bool))]
    private static class KeepEntrySave
    {
        private static bool Prefix(ref Task __result)
        {
            if (ManagedPlayer(RunManager.Instance)?.RunState.CurrentRoom is not RestSiteRoom room || Saving.Contains(room))
                return true;

            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.Proceed))]
    private static class SaveOnProceed
    {
        private static bool Prefix(RunManager __instance)
        {
            if (!__instance.ShouldSave || ManagedPlayer(__instance) is not { } player
                || player.RunState.CurrentRoom is not RestSiteRoom room || Location(player) is not { } location)
                return true;
            if (Saving.Contains(room))
                return false;
            if (IsCompleted(player))
                return true;

            Saving.Add(room);
            TaskHelper.RunSafely(CommitAndProceed(__instance, player, room, location));
            return false;
        }
    }

    private static async Task CommitAndProceed(RunManager manager, Player player, RestSiteRoom room, string location)
    {
        try
        {
            CloseRoom(manager);
            InheritanceProgress.Get(player).CompletedRestSiteLocation = location;
            await SaveManager.Instance.SaveRun(null, saveProgress: false);
        }
        finally
        {
            Saving.Remove(room);
        }
        if (ReferenceEquals(manager.DebugOnlyGetState(), player.RunState) && ReferenceEquals(player.RunState.CurrentRoom, room))
            manager.Proceed();
    }

    private static void CloseRoom(RunManager manager)
    {
        manager.RestSiteSynchronizer.BeforeLocalRestSiteExited();
        if (NRestSiteRoom.Instance is { } ui)
        {
            ui.CallDeferred(NRestSiteRoom.MethodName.UpdateRestSiteOptions);
            ui.CallDeferred("ShowProceedButton");
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.LoadIntoLatestMapCoord))]
    private static class RestoreSavedRestSite
    {
        private static void Prefix(RunManager __instance, ref AbstractRoom? preFinishedRoom)
        {
            if (preFinishedRoom is not null || __instance.DebugOnlyGetState() is not { Players.Count: 1 } run
                || run.CurrentMapPoint?.PointType != MapPointType.RestSite)
                return;

            var player = run.Players[0];
            if (IsCompleted(player))
                preFinishedRoom = new CompletedRestSiteRoom();
            else if (IsLegacyEntry(run, player))
                preFinishedRoom = new RestSiteRoom();
        }

        private static bool IsLegacyEntry(RunState run, Player player)
        {
            if (!InheritanceProgress.IsStoryWindow(player))
                return false;
            var state = InheritanceProgress.Get(player);
            // Older quotes saved after the current room was added to history. Reenter the
            // unspent room without appending it again, so its original offer floor still matches.
            return state.Route == InheritanceRoute.None && state.OfferedAtFloor == run.TotalFloor
                && run.MapPointHistory.Count > run.CurrentActIndex
                && run.MapPointHistory[run.CurrentActIndex].Count == run.VisitedMapCoords.Count
                && run.CurrentMapPointHistoryEntry is { MapPointType: MapPointType.RestSite } entry
                && entry.GetEntry(player.NetId).RestSiteChoices.Count == 0;
        }
    }

    private sealed class CompletedRestSiteRoom : RestSiteRoom
    {
        public override async Task EnterInternal(IRunState? runState, bool isRestoringRoomStackBase)
        {
            await base.EnterInternal(runState, isRestoringRoomStackBase);
            CloseRoom(RunManager.Instance);
        }
    }
}
