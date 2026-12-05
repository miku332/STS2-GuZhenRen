using System.Runtime.CompilerServices;
using GuZhenRen.Cards;
using GuZhenRen.Relics;
using GuZhenRen.RestSite;
using GuZhenRen.Systems;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa;

internal static class LangYaRefinement
{
    private static readonly ConditionalWeakTable<Player, RefinementSession> Sessions = new();

    private sealed class RefinementSession
    {
        public bool Busy { get; set; }
    }

    public static async Task<bool> Craft(Player player, RouteCards route, AbstractRecipeRelic relic)
    {
        var session = Sessions.GetOrCreateValue(player);
        if (session.Busy)
            return false;
        session.Busy = true;
        try
        {
            var ingredients = relic.Ingredients;
            var materials = new List<CardModel>();
            for (var index = 0; index < ingredients.Count; index++)
            {
                var ingredient = ingredients[index];
                var next = index + 1;
                var selected = (await CardSelectCmd.FromDeckGeneric(player, Prompt(ingredient.Prompt),
                    card => !materials.Contains(card) && ShaZhaoRecipeSystem.MatchesIngredient(ingredient, card)
                        && CanFill(ingredients, next, player.Deck.Cards
                            .Where(candidate => !ReferenceEquals(candidate, card) && !materials.Contains(candidate)).ToArray())))
                    .FirstOrDefault();
                if (selected is null)
                    return false;
                materials.Add(selected);
            }

            var result = await Preview(player, [route.Original, route.Revision], Confirmation(materials));
            if (result is null || !materials.Select((card, i) => ShaZhaoRecipeSystem.MatchesIngredient(ingredients[i], card)).All(value => value))
                return false;
            if (!await Commit(player, route, materials, relic, result, replacement: false))
                return false;
            UpdateRestSiteOptions(player);
            return true;
        }
        finally
        {
            session.Busy = false;
        }
    }

    public static void RefreshOptions(Player player, List<RestSiteOption> options)
    {
        if (!LangYaRevisionSettings.Enabled)
        {
            options.RemoveAll(option => option.OptionId == "LANG_YA_REFORGE");
            return;
        }
        var state = InheritanceProgress.Get(player);
        var route = RouteCards.ForSelection(state);
        if (state.RevisionSpent || route is null)
            return;
        if (player.Deck.Cards.Any(card => card.Id == route.Original.Id)
            && !options.Any(option => option.OptionId == "LANG_YA_REFORGE"))
            options.Add(new ReforgeOption(player, route));
    }

    public static void RefreshAfterSettingsChange()
    {
        if (RunManager.Instance?.DebugOnlyGetState() is { CurrentRoom: RestSiteRoom, Players.Count: 1 } run
            && InheritanceProgress.IsStoryWindow(run.Players[0]))
            UpdateRestSiteOptions(run.Players[0]);
        if (!LangYaRevisionSettings.Enabled)
            RefiningSeaReward.RemoveFromOpenScreen();
    }

    private static void UpdateRestSiteOptions(Player player)
    {
        if (RunManager.Instance.RestSiteSynchronizer.GetOptionsForPlayer(player) is not List<RestSiteOption> options)
            return;
        if (InheritanceProgress.Get(player).RevisionSpent)
            options.RemoveAll(option => option.OptionId == "LANG_YA_REFORGE");
        else
            RefreshOptions(player, options);
        NRestSiteRoom.Instance?.CallDeferred(NRestSiteRoom.MethodName.UpdateRestSiteOptions);
    }

    private static bool CanFill(IReadOnlyList<RecipeIngredient> ingredients, int next, IReadOnlyList<CardModel> cards) =>
        next == ingredients.Count || cards.Any(card => ShaZhaoRecipeSystem.MatchesIngredient(ingredients[next], card)
            && CanFill(ingredients, next + 1, cards.Where(candidate => !ReferenceEquals(candidate, card)).ToArray()));

    private static CardSelectorPrefs Prompt(LocString text) =>
        new(text, 1) { Cancelable = true, RequireManualConfirmation = true };

    private static async Task<CardModel?> Preview(Player player, IReadOnlyList<CardModel> cards, LocString prompt) =>
        (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), cards, player, Prompt(prompt))).FirstOrDefault();

    private sealed class ReforgeOption(Player player, RouteCards route) : ModRestSiteOptionTemplate(player), IFreeRestSiteOption
    {
        public override string OptionId => "LANG_YA_REFORGE";
        public override LocString CustomTitle => new("rest_site_ui", OptionId + ".name");
        public override LocString Description => new("rest_site_ui", OptionId + ".description");
        public override RestSiteOptionAssetProfile AssetProfile => new("res://GuZhenRen/images/ui/campfire_shazhao.png");
        public override bool IsEnabled => LangYaRevisionSettings.Enabled && !InheritanceProgress.Get(Owner).RevisionSpent
            && Owner.Deck.Cards.Any(card => card.Id == route.Original.Id);

        public override async Task<bool> OnSelect()
        {
            var session = Sessions.GetOrCreateValue(Owner);
            if (session.Busy || !IsEnabled || !InheritanceProgress.IsStoryWindow(Owner))
                return false;
            session.Busy = true;
            try
            {
                if (await Reforge())
                    UpdateRestSiteOptions(Owner);
                return false; // Match GuZhenRen's original recipe menu and preserve the normal rest-site action.
            }
            finally
            {
                session.Busy = false;
            }
        }

        private async Task<bool> Reforge()
        {
            var original = (await CardSelectCmd.FromDeckGeneric(Owner,
                Prompt(new LocString("rest_site_ui", "LANG_YA_REFORGE.pick")),
                card => card.Id == route.Original.Id)).FirstOrDefault();
            if (original is null)
                return false;
            var losesAttachment = (original.Enchantment is { } enchantment && !enchantment.CanEnchant(route.Revision))
                || (original.Affliction is { } affliction && !affliction.CanAfflict(route.Revision));
            var result = await Preview(Owner, [route.Revision], Confirmation([original], losesAttachment));
            return result is not null && await Commit(Owner, route, [original], null, result, replacement: true);
        }

    }

    private static LocString Confirmation(IEnumerable<CardModel> materials, bool losesAttachment = false)
    {
        var prompt = new LocString("rest_site_ui", losesAttachment ? "LANG_YA_REFORGE.attached" : "LANG_YA_REFINE.confirm");
        prompt.Add("Materials", string.Join("、", materials.Select(card => card.Title)));
        return prompt;
    }

    private static async Task<bool> Commit(Player player, RouteCards route, IReadOnlyList<CardModel> sources,
        AbstractRecipeRelic? recipe, CardModel result, bool replacement)
    {
        var progress = InheritanceProgress.Get(player);
        var run = player.RunState;
        var deck = player.Deck;
        var revised = result.Id == route.Revision.Id;
        if (!LangYaRevisionSettings.Enabled || !InheritanceProgress.IsStoryWindow(player) || run.CurrentRoom is not RestSiteRoom
            || RouteCards.ForSelection(progress)?.Recipe.Id != route.Recipe.Id || progress.RevisionSpent || recipe?.IsCrafted == true
            || sources.Distinct().Count() != sources.Count || sources.Any(card => !deck.Cards.Contains(card)))
            return false;

        var indices = sources.Select(card => deck.Cards.ToList().IndexOf(card)).ToArray();
        var reward = run.CreateCard(result, player);
        var added = reward;
        var history = run.CurrentMapPointHistoryEntry?.GetEntry(player.NetId);
        var gainedCount = history?.CardsGained.Count ?? 0;
        var removed = new List<int>();
        var committed = false;
        CardPileAddResult addResult;
        try
        {
            // Try the standard deck add while all original instances are still present.
            addResult = await CardPileCmd.Add(reward, PileType.Deck, skipVisuals: true);
            added = addResult.cardAdded;
            if (!addResult.success || added.Id != result.Id || sources.Any(card => !deck.Cards.Contains(card)))
                return false;

            if (replacement)
            {
                if (added.Enchantment is null && sources[0].Enchantment is { } enchantment && enchantment.CanEnchant(added))
                    added.EnchantInternal(enchantment.CanonicalInstance.ToMutable(), enchantment.Amount);
                if (added.Affliction is null && sources[0].Affliction is { } affliction && affliction.CanAfflict(added))
                    added.AfflictInternal(affliction.CanonicalInstance.ToMutable(), affliction.Amount);
            }

            using (AbstractBenMingGuCard.EnterSynthesisScope())
            {
                foreach (var source in sources)
                    await Hook.BeforeCardRemoved(run, source);
            }

            for (var i = 0; i < sources.Count; i++)
            {
                deck.RemoveInternal(sources[i], silent: true);
                removed.Add(i);
            }
            if (replacement)
            {
                added.FloorAddedToDeck = sources[0].FloorAddedToDeck;
                deck.RemoveInternal(added, silent: true);
                deck.AddInternal(added, indices[0], silent: true);
            }
            if (recipe is not null)
                recipe.IsCrafted = true;
            if (revised)
            {
                progress.RevisionSpent = true;
                progress.RevisedCardId = added.Id.Entry;
                progress.RevisedCardAcquiredAt = added.FloorAddedToDeck;
                progress.Trial = TrialProgress.Pending;
            }
            committed = true;
        }
        finally
        {
            if (!committed)
            {
                if (deck.Cards.Contains(added))
                    deck.RemoveInternal(added, silent: true);
                foreach (var i in removed.OrderBy(i => indices[i]))
                    deck.AddInternal(sources[i], indices[i], silent: true);
                if (run.ContainsCard(added))
                    added.RemoveFromState();
                if (!ReferenceEquals(added, reward) && run.ContainsCard(reward))
                    reward.RemoveFromState();
                if (history is not null && history.CardsGained.Count > gainedCount)
                    history.CardsGained.RemoveRange(gainedCount, history.CardsGained.Count - gainedCount);
                deck.InvokeContentsChanged();
            }
        }

        foreach (var source in sources)
        {
            history?.CardsRemoved.Add(source.ToSerializable());
            source.RemoveFromState();
        }
        if (!ReferenceEquals(added, reward) && run.ContainsCard(reward))
            reward.RemoveFromState();
        if (!player.DiscoveredCards.Contains(added.Id))
            player.DiscoveredCards.Add(added.Id);
        SaveManager.Instance.MarkCardAsSeen(added);
        recipe?.Flash();
        deck.InvokeContentsChanged();
        deck.InvokeCardRemoveFinished();
        deck.InvokeCardAddFinished();
        CardCmd.PreviewCardPileAdd([addResult], 2f);
        return true;
    }
}
