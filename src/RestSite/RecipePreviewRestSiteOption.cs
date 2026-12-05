using GuZhenRen.Cards;
using GuZhenRen.LangYa;
using GuZhenRen.Relics;
using GuZhenRen.Systems;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.RestSite;

internal sealed class RecipePreviewRestSiteOption(Player player)
    : ModRestSiteOptionTemplate(player), IFreeRestSiteOption
{
    private bool _open;

    public static bool AddTo(Player player, ICollection<RestSiteOption> options)
    {
        if (RunManager.Instance.NetService?.Type != NetGameType.Singleplayer
            || options.OfType<RecipePreviewRestSiteOption>().Any())
            return false;
        options.Add(new RecipePreviewRestSiteOption(player));
        return true;
    }

    public override string OptionId => "GU_ZHEN_REN_RECIPE_PREVIEW";
    public override LocString CustomTitle => Text("name");
    public override LocString Description => Text("description");
    public override RestSiteOptionAssetProfile AssetProfile =>
        new("res://GuZhenRen/images/ui/campfire_shazhao.png");

    public override async Task<bool> OnSelect()
    {
        if (_open || RunManager.Instance.NetService?.Type != NetGameType.Singleplayer)
            return false;
        _open = true;
        try
        {
            var owned = Owner.Relics.OfType<AbstractRecipeRelic>().ToArray();
            var route = InheritanceProgress.IsStoryWindow(Owner)
                ? InheritanceProgress.Get(Owner) : null;
            var offers = route is { Route: InheritanceRoute.None }
                && route.OfferedAtFloor == Owner.RunState.TotalFloor
                ? InheritanceOffer.Available(Owner) : [];
            var selectedOffer = route is null ? null : InheritanceOffer.Selected(route);
            var recipes = owned.Concat(offers.Select(offer => offer.Recipe)).DistinctBy(recipe => recipe.Id).ToArray();
            if (recipes.Length == 0)
                return false;

            var original = await InspectCards(recipes.Select(recipe => recipe.RewardCard).ToArray(), "choose");
            if (original is null)
                return false;

            var recipe = recipes.First(candidate => candidate.RewardCard.Id == original.Id);
            var isSelected = selectedOffer?.Recipe.Id == recipe.Id;
            var offer = isSelected ? selectedOffer : offers.FirstOrDefault(offer => offer.Recipe.Id == recipe.Id);
            var variant = LangYaRevisionSettings.Enabled ? offer?.RevisionPath : null;
            var deck = Owner.Deck.Cards;
            var matches = ShaZhaoRecipeSystem.MatchMaterials(recipe, deck);
            var missing = matches.Count(index => index < 0);
            var title = Text("title");
            title.Add("Recipe", recipe.RewardCard.Title);
            var body = Text("details");
            body.Add("Status", Text(recipe.IsCrafted ? "spent" :
                owned.All(item => item.Id != recipe.Id) ? "candidate" :
                missing == 0 ? "ready" : "incomplete").GetFormattedText());
            body.Add("Materials", FormatMaterials(recipe, deck, matches));
            body.Add("Upgrade", !recipe.IsCrafted && missing > 0 ? UpgradeHint(recipe, deck, missing) : "");
            body.Add("Revision", variant is null ? "" : RevisionLine(variant));
            body.Add("Progress", isSelected && route is not null && variant is not null
                ? ProgressLine(route, variant, recipe, missing) : "");

            var showCards = await RestSiteConfirmation.Show(body, title,
                variant is null ? null : Text("close"), Text(variant is null ? "close" : "compare"));
            if (showCards && variant is not null && LangYaRevisionSettings.Enabled)
                await InspectCards([variant.Original, variant.Revision], "compare_hint");
            return false;
        }
        finally
        {
            _open = false;
        }
    }

    private async Task<CardModel?> InspectCards(IReadOnlyList<CardModel> cards, string prompt) =>
        (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), cards, Owner,
            new CardSelectorPrefs(Text(prompt), 1) { Cancelable = true, RequireManualConfirmation = true }))
        .FirstOrDefault();

    internal static string FormatMaterials(AbstractRecipeRelic recipe, IReadOnlyList<CardModel> deck, int[]? matches = null)
    {
        matches ??= ShaZhaoRecipeSystem.MatchMaterials(recipe, deck);
        return string.Join("\n\n", recipe.Ingredients.Select((ingredient, i) =>
        {
            var line = Text(matches[i] < 0 ? "missing" : "matched");
            line.Add("Requirement", ingredient.Prompt.GetFormattedText());
            if (matches[i] >= 0)
                line.Add("Card", deck[matches[i]].Title);
            return line.GetFormattedText();
        }));
    }

    private static string UpgradeHint(AbstractRecipeRelic recipe, IReadOnlyList<CardModel> deck, int missing)
    {
        var simulatedDeck = deck.ToArray();
        var candidates = new List<string>();
        for (var i = 0; i < deck.Count; i++)
        {
            var card = deck[i];
            if (card is not GuZhenRenCardTemplate { IsUpgradable: true })
                continue;

            // Replace the original for matching so the two versions never fill separate slots.
            var upgraded = (CardModel)card.MutableClone();
            upgraded.UpgradeInternal(silent: true);
            upgraded.FinalizeUpgradeInternal();
            simulatedDeck[i] = upgraded;
            var remaining = ShaZhaoRecipeSystem.MatchMaterials(recipe, simulatedDeck).Count(index => index < 0);
            simulatedDeck[i] = card;
            if (remaining < missing)
                candidates.Add(card.Title);
        }

        if (candidates.Count == 0)
            return "";
        var hint = Text(missing == 1 ? "upgrade_completes" : "upgrade_helps");
        hint.Add("Cards", string.Join(" / ", candidates.Distinct()));
        return "\n\n" + hint.GetFormattedText();
    }

    private static string RevisionLine(RouteCards route)
    {
        var text = Text("revision");
        text.Add("Card", route.Revision.Title);
        return "\n" + text.GetFormattedText();
    }

    private string ProgressLine(InheritanceState state, RouteCards route, AbstractRecipeRelic recipe, int missing)
    {
        var key = state.Trial switch
        {
            TrialProgress.Pending when LangYaTrial.FindRevision(Owner, state) is null => "trial_card_missing",
            TrialProgress.Pending => "trial_pending",
            TrialProgress.Active => "trial_active",
            TrialProgress.Failed => "trial_failed",
            TrialProgress.RewardPending => "trial_reward_pending",
            TrialProgress.Claimed => "trial_claimed",
            TrialProgress.Skipped => "trial_skipped",
            _ when state.RevisionSpent => "progress_closed",
            _ when Owner.Deck.Cards.Any(card => card.Id == route.Original.Id) => "progress_reforge",
            _ when recipe.IsCrafted => "progress_original_missing",
            _ when missing == 0 => "progress_refine",
            _ => "progress_materials"
        };
        return "\n" + Text(key).GetFormattedText();
    }

    private static LocString Text(string key) => new("rest_site_ui", "GU_ZHEN_REN_RECIPE_PREVIEW." + key);
}
