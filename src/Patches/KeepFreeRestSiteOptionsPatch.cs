using System.Runtime.CompilerServices;
using GuZhenRen.RestSite;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace GuZhenRen.Patches;

[HarmonyPatch]
internal static class KeepFreeRestSiteOptionsPatch
{
    private sealed class Choice(Player player, RestSiteSynchronizer synchronizer)
    {
        public Player Player { get; } = player;
        public RestSiteSynchronizer Synchronizer { get; } = synchronizer;
        public bool KeepOnlyFreeOptions { get; set; }
    }

    private static readonly ConditionalWeakTable<Player, Choice> PendingChoices = new();

    private static bool IsFree(RestSiteOption option) =>
        option is AssembleShaZhaoRestSiteOption or IFreeRestSiteOption;

    [HarmonyPatch(typeof(RestSiteSynchronizer), "ChooseOption", typeof(Player), typeof(int))]
    [HarmonyPrefix]
    private static void BeforeChoice(RestSiteSynchronizer __instance, Player player, int optionIndex, out Choice? __state)
    {
        __state = null;
        var options = __instance.GetOptionsForPlayer(player);
        if (optionIndex < 0 || optionIndex >= options.Count
            || options[optionIndex] is not (HealRestSiteOption or SmithRestSiteOption)
            || !options.Any(IsFree) || PendingChoices.TryGetValue(player, out _))
            return;

        __state = new Choice(player, __instance);
        PendingChoices.Add(player, __state);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ShouldDisableRemainingRestSiteOptions))]
    [HarmonyPostfix]
    private static void KeepRoomOpen(IRunState runState, Player player, ref bool __result)
    {
        if (!__result || player.RunState != runState || !PendingChoices.TryGetValue(player, out var choice)
            || choice.Synchronizer.GetOptionsForPlayer(player) is not List<RestSiteOption> options
            || !options.Any(IsFree))
            return;

        // Let the synchronizer remove the chosen action and leave its completion
        // task open. A relic that already grants extra actions keeps its own flow.
        choice.KeepOnlyFreeOptions = true;
        __result = false;
    }

    [HarmonyPatch(typeof(RestSiteSynchronizer), "ChooseOption", typeof(Player), typeof(int))]
    [HarmonyPostfix]
    private static void AfterChoice(ref Task<bool> __result, Choice? __state)
    {
        if (__state is not null)
            __result = FinishChoice(__result, __state);
    }

    [HarmonyPatch(typeof(RestSiteSynchronizer), "ChooseOption", typeof(Player), typeof(int))]
    [HarmonyFinalizer]
    private static void OnSynchronousFailure(Exception? __exception, Choice? __state)
    {
        if (__exception is not null && __state is not null)
            PendingChoices.Remove(__state.Player);
    }

    private static async Task<bool> FinishChoice(Task<bool> original, Choice choice)
    {
        try
        {
            var succeeded = await original;
            if (succeeded && choice.KeepOnlyFreeOptions
                && choice.Synchronizer.GetOptionsForPlayer(choice.Player) is List<RestSiteOption> options)
            {
                options.RemoveAll(option => !IsFree(option));
            }
            return succeeded;
        }
        finally
        {
            PendingChoices.Remove(choice.Player);
        }
    }
}
