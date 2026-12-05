using GuZhenRen.Cards;
using GuZhenRen.Relics;
using GuZhenRen.RestSite;
using GuZhenRen.Systems;
using GuZhenRen.Tags;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa;

internal static class LangYaGuExchange
{
    public const string OptionId = "LANG_YA_GU_EXCHANGE";
    private const int OfferLimit = 10;
    private sealed record Offer(GuZhenRenCardTemplate Card, GuZhenRenCardTemplate Preview, string? UnavailableReason = null);

    public static void AddOption(Player player, InheritanceState state, List<RestSiteOption> options)
    {
        if (IsAvailable(state, player.RunState.TotalFloor))
            options.Add(new ExchangeOption(player, options));
    }

    internal static RestSiteOption EventOption(Player player) => new ExchangeOption(player, []);

    private static bool IsAvailable(InheritanceState state, int floor) => state.Route == InheritanceRoute.Exchange
        || (state.Route == InheritanceRoute.None && state.OfferedAtFloor == floor);

    private static int Fee(InheritanceState state) => state.ExchangeCount switch { 0 => 0, 1 => 150, 2 => 225, _ => 300 };

    private static bool IsTradeable(GuZhenRenCardTemplate card) => card is not (AbstractBenMingGuCard or AbstractShaZhaoCard)
        && card.IsRemovable && card.Rank is >= 1 and <= 9
        && card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
        && card.Type is CardType.Attack or CardType.Skill or CardType.Power;

    private static Offer CreateOffer(GuZhenRenCardTemplate target, GuZhenRenCardTemplate source)
    {
        if (target.Id == source.Id)
            return new Offer(target, target, "same_card");
        if (target.MaxUpgradeLevel < source.CurrentUpgradeLevel)
            return new Offer(target, target, "upgrade_incompatible");

        var preview = (GuZhenRenCardTemplate)target.ToMutable();
        preview.Owner = source.Owner;
        for (var i = 0; i < source.CurrentUpgradeLevel; i++)
        {
            preview.UpgradeInternal(silent: true);
            preview.FinalizeUpgradeInternal();
        }
        if (!CanCarryAttachments(preview, source))
            return new Offer(target, preview, "attachment_incompatible");
        Attach(preview, source);
        return new Offer(target, preview);
    }

    private static bool CanCarryAttachments(CardModel target, CardModel source) =>
        (source.Enchantment is not { } enchantment || enchantment.CanEnchant(target))
        && (source.Affliction is not { } affliction || affliction.CanAfflict(target));

    private static void Attach(CardModel target, CardModel source)
    {
        if (source.Enchantment is { } enchantment)
            target.EnchantInternal(enchantment.CanonicalInstance.ToMutable(), enchantment.Amount);
        if (source.Affliction is { } affliction)
            target.AfflictInternal(affliction.CanonicalInstance.ToMutable(), affliction.Amount);
        target.FinalizeUpgradeInternal();
    }

    private static GuZhenRenCardTemplate[] GetStock(Player player, CardRarity rarity)
    {
        var run = player.RunState;
        var rng = new Rng(run.Rng.Seed, $"guzhenren_exchange_{player.NetId}_{run.TotalFloor}_{rarity}");
        var candidates = ModelDb.AllCards.OfType<GuZhenRenCardTemplate>()
            .Where(card => card.Rarity == rarity && card.CanBeGeneratedByModifiers && IsTradeable(card))
            .OrderBy(card => card.Id.Entry, StringComparer.Ordinal)
            .OrderBy(_ => rng.NextInt(int.MaxValue)).ToArray();
        var stock = candidates.DistinctBy(card => card.Type).ToList();
        var schools = stock.SelectMany(GuZhenRenTagRules.GetEffectiveDaoTags).ToHashSet();
        foreach (var card in candidates)
        {
            if (stock.Count == OfferLimit)
                break;
            var tags = GuZhenRenTagRules.GetEffectiveDaoTags(card).ToArray();
            if (!tags.Any(tag => !schools.Contains(tag)))
                continue;
            stock.Add(card);
            schools.UnionWith(tags);
        }
        return stock.Concat(candidates).DistinctBy(card => card.Id).Take(OfferLimit).ToArray();
    }

    private static string LostRecipes(Player player, CardModel source, CardModel target)
    {
        var deck = player.Deck.Cards;
        var proposed = deck.Select(card => ReferenceEquals(card, source) ? target : card).ToArray();
        var lost = ShaZhaoRecipeSystem.GetAvailableRecipes(player)
            .Where(recipe => ShaZhaoRecipeSystem.MatchMaterials(recipe, deck).All(index => index >= 0)
                && ShaZhaoRecipeSystem.MatchMaterials(recipe, proposed).Any(index => index < 0))
            .Select(recipe => recipe.RewardCard.Title).ToArray();
        if (lost.Length == 0)
            return "";
        var warning = Text("recipe_warning");
        warning.Add("Recipes", string.Join(" / ", lost));
        return "\n\n" + warning.GetFormattedText();
    }

    private static LocString ConfirmText(Player player, GuZhenRenCardTemplate source, Offer offer, int fee)
    {
        var body = Text("confirm_body");
        body.Add("Outgoing", Describe(source));
        body.Add("Incoming", Describe(offer.Preview));
        body.Add("Fee", fee);
        body.Add("Warning", offer.UnavailableReason is { } reason
            ? "\n\n" + Text(reason).GetFormattedText()
            : LostRecipes(player, source, offer.Preview));
        body.Add("Funds", player.Gold >= fee ? "" : "\n" + Text("insufficient").GetFormattedText());
        return body;
    }

    private static string Describe(GuZhenRenCardTemplate card)
    {
        var rarity = Text(card.Rarity switch { CardRarity.Common => "common", CardRarity.Uncommon => "uncommon", _ => "rare" });
        var description = Text("card_info");
        description.Add("Card", card.Title);
        description.Add("Rank", card.Rank);
        description.Add("Rarity", rarity.GetFormattedText());
        description.Add("Level", card.CurrentUpgradeLevel);
        return description.GetFormattedText();
    }

    private static bool CanCommit(Player player, InheritanceState state, int floor, int fee, CardModel source) =>
        InheritanceProgress.IsStoryWindow(player) && (player.RunState.CurrentRoom is RestSiteRoom || LangYaEncounter.IsCurrent(player))
        && player.RunState.TotalFloor == floor && IsAvailable(state, floor) && state.LastExchangeFloor != floor
        && Fee(state) == fee && player.Gold >= fee && player.Deck.Cards.Contains(source);

    private static async Task<bool> Commit(Player player, InheritanceState state, int floor, int fee,
        GuZhenRenCardTemplate source, Offer offer)
    {
        if (!CanCommit(player, state, floor, fee, source) || !IsTradeable(source) || offer.Card.Rarity != source.Rarity
            || !GetStock(player, source.Rarity).Any(card => card.Id == offer.Card.Id))
            return false;
        var current = CreateOffer(offer.Card, source);
        var preview = current.Preview;
        if (current.UnavailableReason is not null || preview.CurrentUpgradeLevel != offer.Preview.CurrentUpgradeLevel
            || preview.Enchantment?.Id != offer.Preview.Enchantment?.Id || preview.Affliction?.Id != offer.Preview.Affliction?.Id)
            return false;

        var run = player.RunState;
        var deck = player.Deck;
        var sourceIndex = deck.Cards.ToList().IndexOf(source);
        var sourceSave = source.ToSerializable();
        var history = run.CurrentMapPointHistoryEntry?.GetEntry(player.NetId);
        var gainedCount = history?.CardsGained.Count ?? 0;
        var received = run.CreateCard(offer.Card, player);
        var added = received;
        var removed = false;
        var committed = false;
        var goldBeforeCharge = player.Gold;
        var spentBeforeCharge = history?.GoldSpent ?? 0;
        var charging = false;
        try
        {
            for (var i = 0; i < preview.CurrentUpgradeLevel; i++)
            {
                received.UpgradeInternal(silent: true);
                received.FinalizeUpgradeInternal();
            }
            Attach(received, source);
            var result = await CardPileCmd.Add(received, PileType.Deck, skipVisuals: true);
            added = result.cardAdded;
            if (!result.success || !ReferenceEquals(added, received) || received is not GuZhenRenCardTemplate traded
                || traded.Rank != preview.Rank || traded.CurrentUpgradeLevel != preview.CurrentUpgradeLevel)
                return false;

            await Hook.BeforeCardRemoved(run, source);
            if (!CanCommit(player, state, floor, fee, source) || !deck.Cards.Contains(added))
                return false;
            deck.RemoveInternal(source, silent: true);
            removed = true;
            deck.RemoveInternal(added, silent: true);
            deck.AddInternal(added, sourceIndex, silent: true);

            goldBeforeCharge = player.Gold;
            spentBeforeCharge = history?.GoldSpent ?? 0;
            charging = fee > 0;
            if (charging)
                await PlayerCmd.LoseGold(fee, player, GoldLossType.Spent);

            state.Route = InheritanceRoute.Exchange;
            state.ExchangeCount++;
            state.LastExchangeFloor = floor;
            committed = true;
        }
        finally
        {
            if (!committed)
            {
                if (charging)
                {
                    player.Gold = goldBeforeCharge;
                    if (history is not null)
                        history.GoldSpent = spentBeforeCharge;
                }
                if (deck.Cards.Contains(added))
                    deck.RemoveInternal(added, silent: true);
                if (removed)
                    deck.AddInternal(source, sourceIndex, silent: true);
                if (run.ContainsCard(added))
                    added.RemoveFromState();
                if (!ReferenceEquals(added, received) && run.ContainsCard(received))
                    received.RemoveFromState();
                if (history is not null && history.CardsGained.Count > gainedCount)
                    history.CardsGained.RemoveRange(gainedCount, history.CardsGained.Count - gainedCount);
                deck.InvokeContentsChanged();
            }
        }

        history?.CardsRemoved.Add(sourceSave);
        source.RemoveFromState();
        if (!player.DiscoveredCards.Contains(added.Id))
            player.DiscoveredCards.Add(added.Id);
        SaveManager.Instance.MarkCardAsSeen(added);
        deck.InvokeContentsChanged();
        deck.InvokeCardRemoveFinished();
        deck.InvokeCardAddFinished();
        return true;
    }

    private sealed class ExchangeOption(Player player, List<RestSiteOption> options)
        : ModRestSiteOptionTemplate(player), IFreeRestSiteOption
    {
        private bool _open;
        public override string OptionId => LangYaGuExchange.OptionId;
        public override LocString CustomTitle => Text("name");
        public override RestSiteOptionAssetProfile AssetProfile => new("res://GuZhenRen/images/ui/campfire_shazhao.png");
        public override bool IsEnabled => InheritanceProgress.Get(Owner).LastExchangeFloor != Owner.RunState.TotalFloor
            && Owner.Deck.Cards.OfType<GuZhenRenCardTemplate>().Any(IsTradeable);

        public override LocString Description
        {
            get
            {
                var state = InheritanceProgress.Get(Owner);
                var key = state.LastExchangeFloor == Owner.RunState.TotalFloor ? "done" :
                    !IsEnabled ? "no_source" : state.Route == InheritanceRoute.None ? "first" : "fee";
                var description = Text(key);
                description.Add("Fee", Fee(state));
                return description;
            }
        }

        public override async Task<bool> OnSelect()
        {
            var state = InheritanceProgress.Get(Owner);
            var floor = Owner.RunState.TotalFloor;
            if (_open || !IsEnabled || !InheritanceProgress.IsStoryWindow(Owner) || !IsAvailable(state, floor))
                return false;
            _open = true;
            try
            {
                while (true)
                {
                    var sources = Owner.Deck.Cards.OfType<GuZhenRenCardTemplate>().Where(IsTradeable).ToArray();
                    if (await Pick(sources, "choose_outgoing") is not GuZhenRenCardTemplate source)
                        return false;

                    var offers = GetStock(Owner, source.Rarity).Select(card => CreateOffer(card, source)).ToArray();
                    if (offers.Length == 0)
                    {
                        await RestSiteConfirmation.Show(Text("no_offer"), CustomTitle, null, Text("close"));
                        continue;
                    }
                    if (await ReviewOffers(state, floor, source, offers))
                        return false;
                }
            }
            finally
            {
                _open = false;
            }
        }

        private async Task<bool> ReviewOffers(InheritanceState state, int floor, GuZhenRenCardTemplate source, Offer[] offers)
        {
            var cards = offers.Select(offer => (CardModel)offer.Preview).ToArray();
            while (await Pick(cards, "choose_incoming") is { } selected)
            {
                var choice = offers.First(offer => offer.Card.Id == selected.Id);
                var fee = Fee(state);
                var canTrade = Owner.Gold >= fee && choice.UnavailableReason is null;
                if (!await RestSiteConfirmation.Show(ConfirmText(Owner, source, choice, fee),
                        Text("confirm_title"), Text("back"), Text("confirm"), canConfirm: canTrade) || !canTrade)
                    continue;

                if (await Commit(Owner, state, floor, fee, source, choice))
                {
                    options.RemoveAll(option => option.OptionId == "LANG_YA_INHERITANCE");
                    NRestSiteRoom.Instance?.CallDeferred(NRestSiteRoom.MethodName.UpdateRestSiteOptions);
                }
                else
                    await RestSiteConfirmation.Show(Text("trade_failed"), CustomTitle, null, Text("close"));
                return true;
            }
            return false;
        }

        private async Task<CardModel?> Pick(IReadOnlyList<CardModel> cards, string key) =>
            (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), cards, Owner,
                new CardSelectorPrefs(Text(key), 1) { Cancelable = true, RequireManualConfirmation = true })).FirstOrDefault();
    }

    private static LocString Text(string key) => new("rest_site_ui", OptionId + "." + key);
}
