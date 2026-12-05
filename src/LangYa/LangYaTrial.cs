using System.Runtime.CompilerServices;
using GuZhenRen.Systems;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace GuZhenRen.LangYa;

internal static class LangYaTrial
{
    // A loaded battle starts fresh in 0.114.0. Keep turn-level state on the battle
    // instance and persist its floor and final settlement in the run slot.
    private sealed class Battle
    {
        public int Starts { get; set; }
        public bool Played { get; set; }
    }

    private static readonly ConditionalWeakTable<ICombatState, Battle> Battles = new();

    internal static CardModel? FindRevision(Player player, InheritanceState progress) =>
        player.Deck.Cards.FirstOrDefault(card => card.Id.Entry == progress.RevisedCardId
            && (progress.RevisedCardAcquiredAt is null || card.FloorAddedToDeck == progress.RevisedCardAcquiredAt));

    private static bool TryBind(ICombatState combat, Player player, out CardModel? revision)
    {
        revision = null;
        if (!LangYaRevisionSettings.Enabled || !InheritanceProgress.IsStoryWindow(player)
            || player.RunState.CurrentRoom is not CombatRoom room
            || !ReferenceEquals(room.CombatState, combat))
            return false;
        var progress = InheritanceProgress.Get(player);
        if (room.RoomType == RoomType.Boss && player.RunState.CurrentActIndex == 2)
        {
            if (progress.Trial is TrialProgress.Pending or TrialProgress.Active)
                progress.Trial = TrialProgress.Failed;
            progress.RevisionSpent = true;
            return false;
        }
        if (progress.Trial is not (TrialProgress.Pending or TrialProgress.Active))
            return false;
        var floor = player.RunState.TotalFloor;
        if (progress.Trial == TrialProgress.Active && progress.TrialFloor != floor)
        {
            progress.Trial = TrialProgress.Failed;
            return false;
        }
        if (room.RoomType is not (RoomType.Monster or RoomType.Elite) || room.ParentEventId is not null
            || player.RunState.CurrentRoomCount != 1 || !room.Encounter.ShouldGiveRewards || room.IsPreFinished)
            return false;
        revision = FindRevision(player, progress);
        if (revision is null)
        {
            progress.Trial = TrialProgress.Failed;
            return false;
        }
        progress.Trial = TrialProgress.Active;
        progress.TrialFloor = floor;
        Battles.GetOrCreateValue(combat);
        return true;
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeHandDraw))]
    private static class OpeningHand
    {
        private static void Postfix(ICombatState combatState, Player player, ref Task __result) =>
            __result = MoveRevisionToTop(__result, combatState, player);

        private static async Task MoveRevisionToTop(Task original, ICombatState combat, Player player)
        {
            await original;
            if (combat.RoundNumber != 1 || !TryBind(combat, player, out var revision)
                || Battles.GetOrCreateValue(combat).Starts != 0)
                return;
            var draw = CardPile.Get(PileType.Draw, player);
            var card = draw?.Cards.FirstOrDefault(candidate =>
                ReferenceEquals(candidate.DeckVersion, revision) && !candidate.IsClone);
            if (card is not null)
                draw!.MoveToTopInternal(card);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterPlayerTurnStart))]
    private static class BlockOnTurnStart
    {
        private static void Postfix(ICombatState combatState, Player player, ref Task __result) =>
            __result = ApplyBlock(__result, combatState, player);

        private static async Task ApplyBlock(Task original, ICombatState combat, Player player)
        {
            await original;
            if (!TryBind(combat, player, out _))
                return;
            var battle = Battles.GetOrCreateValue(combat);
            if (++battle.Starts > 2)
                return;
            var enemy = combat.Enemies.Where(creature => !creature.IsDead)
                .OrderByDescending(creature => creature.CurrentHp).FirstOrDefault();
            if (enemy is not null)
                await CreatureCmd.GainBlock(enemy, 8, ValueProp.Unpowered, null);
        }
    }

    // Capture successful card play before the next victory/rewards step.
    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
    private static class TrackRevision
    {
        private static void Prefix(ICombatState combatState, CardPlay cardPlay)
        {
            if (!LangYaRevisionSettings.Enabled || cardPlay.IsAutoPlay || cardPlay.Card.IsClone
                || !Battles.TryGetValue(combatState, out var battle))
                return;
            var player = cardPlay.Card.Owner;
            var progress = InheritanceProgress.Get(player);
            if (progress.Trial == TrialProgress.Active && FindRevision(player, progress) is { } revision
                && ReferenceEquals(cardPlay.Card.DeckVersion, revision))
                battle.Played = true;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
    private static class CompleteTrial
    {
        private static void Prefix(IRunState runState, ICombatState? combatState, CombatRoom room)
        {
            if (!LangYaRevisionSettings.Enabled || combatState is null || !Battles.TryGetValue(combatState, out var battle))
                return;
            var player = runState.Players.Single();
            var progress = InheritanceProgress.Get(player);
            if (progress.Trial != TrialProgress.Active)
                return;
            progress.Trial = battle.Played && room.Encounter.ShouldGiveRewards
                ? TrialProgress.RewardPending : TrialProgress.Failed;
            if (progress.Trial == TrialProgress.RewardPending)
                room.AddExtraReward(player, new RefiningSeaReward(player));
        }
    }

    [HarmonyPatch(typeof(CombatRoom), nameof(CombatRoom.Exit))]
    private static class LeaveTrialRoom
    {
        private static void Postfix(CombatRoom __instance, IRunState? runState)
        {
            if (runState?.Players.Count != 1 || !Battles.TryGetValue(__instance.CombatState, out _))
                return;
            var progress = InheritanceProgress.Get(runState.Players[0]);
            if (progress.Trial == TrialProgress.Active)
                progress.Trial = TrialProgress.Failed;
            else if (progress.Trial == TrialProgress.RewardPending)
                progress.Trial = TrialProgress.Skipped;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyRewards))]
    private static class FilterResolvedReward
    {
        private static void Postfix(Player player, List<Reward> rewards)
        {
            if (rewards.Any(reward => reward is RefiningSeaReward)
                && (!LangYaRevisionSettings.Enabled || InheritanceProgress.Get(player).Trial != TrialProgress.RewardPending))
                rewards.RemoveAll(reward => reward is RefiningSeaReward);
        }
    }
}
