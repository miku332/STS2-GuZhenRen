using GuZhenRen.RestSite;
using GuZhenRen.Systems;
using HarmonyLib;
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
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa;

[HarmonyPatch(typeof(RestSiteOption), nameof(RestSiteOption.Generate))]
internal static class InheritanceRestSite
{
    internal const int CorePrice = 65;

    private static void Postfix(Player player, List<RestSiteOption> __result)
    {
        if (!InheritanceProgress.IsStoryWindow(player) || LangYaRestSiteSave.IsCompleted(player))
            return;

        var progress = InheritanceProgress.Get(player);
        var floor = player.RunState.TotalFloor;
        if (!LangYaEncounter.UseEvent && progress.Route == InheritanceRoute.None)
        {
            progress.OfferedAtFloor ??= floor;
            if (progress.OfferedAtFloor == floor)
            {
                __result.Add(new InheritanceOption(player, __result));
                RecipePreviewRestSiteOption.AddTo(player, __result);
            }
        }
        else if (progress.PurchasePending && progress.OfferedAtFloor == floor)
        {
            if (InheritanceOffer.Selected(progress) is { } offer)
                __result.Add(new PurchaseCoreOption(player, __result, offer));
        }
        if (!LangYaEncounter.UseEvent || progress.Route == InheritanceRoute.Exchange)
            LangYaGuExchange.AddOption(player, progress, __result);
        LangYaRefinement.RefreshOptions(player, __result);
    }

    internal static Task OpenInheritance(Player player) => new InheritanceOption(player, []).OnSelect();

    internal static Task BuyEventCore(Player player, InheritanceOffer offer) => new PurchaseCoreOption(player, [], offer).OnSelect();

    private static void Refresh() =>
        NRestSiteRoom.Instance?.CallDeferred(NRestSiteRoom.MethodName.UpdateRestSiteOptions);

    private abstract class LangYaOption(Player player) : ModRestSiteOptionTemplate(player), IFreeRestSiteOption
    {
        protected static LocString Text(string key) => new("rest_site_ui", key);
        private bool _selecting;

        public sealed override async Task<bool> OnSelect()
        {
            if (_selecting)
                return false;
            _selecting = true;
            try
            {
                await ChooseAsync();
                return false; // The dialog and purchase do not spend the campfire action.
            }
            finally
            {
                _selecting = false;
            }
        }

        protected abstract Task ChooseAsync();

        public override RestSiteOptionAssetProfile AssetProfile =>
            new("res://GuZhenRen/images/ui/campfire_shazhao.png");

        protected static async Task<CardModel?> Select(Player player, IEnumerable<CardModel> cards, string key,
            IReadOnlyDictionary<ModelId, string>? materials = null) =>
            (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), cards.ToList(), player,
                new CardSelectorPrefs(materials is null ? Text(key) : RecipeMaterialsPanel.Attach(Text(key), materials), 1)
                { Cancelable = true, RequireManualConfirmation = true }))
            .FirstOrDefault();
    }

    private sealed class InheritanceOption(Player player, List<RestSiteOption> options) : LangYaOption(player)
    {
        public override string OptionId => "LANG_YA_INHERITANCE";
        public override LocString CustomTitle => Text("LANG_YA_INHERITANCE.name");
        public override LocString Description => Text("LANG_YA_INHERITANCE.description");

        protected override async Task ChooseAsync()
        {
            var progress = InheritanceProgress.Get(Owner);
            if (progress.Route != InheritanceRoute.None || !InheritanceProgress.IsStoryWindow(Owner)
                || progress.OfferedAtFloor != Owner.RunState.TotalFloor)
                return;

            var route = await ChooseOffer();
            if (route is null || progress.Route != InheritanceRoute.None)
                return;
            if (route.OwnedRecipe(Owner) is null)
                await RelicCmd.Obtain((RelicModel)route.Recipe.ToMutable(), Owner);

            progress.Route = route.Route;
            progress.ChosenRecipeId = route.Recipe.Id.Entry;
            progress.PurchasePending = route.CanBuy(Owner);
            options.RemoveAll(option => option == this || option.OptionId == LangYaGuExchange.OptionId);
            route.OwnedRecipe(Owner)?.TryModifyRestSiteOptions(Owner, options);
            if (progress.PurchasePending)
                options.Add(new PurchaseCoreOption(Owner, options, route));
            LangYaRefinement.RefreshOptions(Owner, options);

            Refresh();
        }

        private async Task<InheritanceOffer?> ChooseOffer()
        {
            var choices = InheritanceOffer.Available(Owner);
            if (choices.Length == 0)
                return null;

            var materials = choices.ToDictionary(offer => offer.Original.Id, offer =>
            {
                var requirements = RecipePreviewRestSiteOption.FormatMaterials(offer.Recipe, Owner.Deck.Cards);
                return offer.Recipe is GuZhenRen.Relics.RecipeXingXiuQiPan
                    ? requirements + "\n\n" + Text("LANG_YA_INHERITANCE.chess_material_note").GetFormattedText()
                    : requirements;
            });
            while (await Select(Owner, choices.Select(offer => offer.Original), LangYaRevisionSettings.Enabled
                ? "LANG_YA_INHERITANCE.choose" : "LANG_YA_INHERITANCE.choose_original", materials) is { } selected)
            {
                var offer = choices.First(choice => choice.Original.Id == selected.Id);
                if (!LangYaRevisionSettings.Enabled || await InheritanceConfirmation.Show(offer.RevisionPath))
                    return offer;
            }
            return null;
        }
    }

    private sealed class PurchaseCoreOption(Player player, List<RestSiteOption> options, InheritanceOffer offer) : LangYaOption(player)
    {
        public override string OptionId => "LANG_YA_BUY_CORE";
        public override LocString CustomTitle => Text("LANG_YA_BUY_CORE.name");
        public override bool IsEnabled => Owner.Gold >= CorePrice && offer.CanBuy(Owner);
        public override LocString Description => Text(IsEnabled ? "LANG_YA_BUY_CORE.description" : "LANG_YA_BUY_CORE.unavailable");

        protected override async Task ChooseAsync()
        {
            var progress = InheritanceProgress.Get(Owner);
            if (offer.Core is not { } core || !IsEnabled || !progress.PurchasePending || progress.OfferedAtFloor != Owner.RunState.TotalFloor)
                return;
            var card = await Select(Owner, [core], "LANG_YA_BUY_CORE.confirm");
            if (card is not null && IsEnabled)
            {
                var reward = Owner.RunState.CreateCard(core, Owner);
                if (Hook.ShouldAddToDeck(Owner.RunState, reward, out _))
                {
                    var result = await CardPileCmd.Add(reward, PileType.Deck);
                    if (result.success)
                    {
                        await PlayerCmd.LoseGold(CorePrice, Owner);
                        result.cardAdded.Pile?.InvokeCardAddFinished();
                    }
                }
                if (!Owner.Deck.Cards.Contains(reward) && Owner.RunState.ContainsCard(reward))
                    reward.RemoveFromState();
            }
            progress.PurchasePending = false;
            options.Remove(this);
            Refresh();
        }
    }
}
