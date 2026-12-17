using GuZhenRen.Systems;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.RestSite;

internal sealed class RecipePreviewRestSiteOption(Player player) : ModRestSiteOptionTemplate(player)
{
    public override string OptionId => "GU_ZHEN_REN_RECIPE_PREVIEW";
    public override LocString CustomTitle => Text("name");
    public override LocString Description => Text("description");
    public override RestSiteOptionAssetProfile AssetProfile => new("res://GuZhenRen/images/ui/campfire_shazhao.png");

    public override async Task<bool> OnSelect()
    {
        var recipes = ShaZhaoRecipeSystem.GetAvailableRecipes(Owner).DistinctBy(r => r.RewardCard.Id).ToList();
        if (recipes.Count == 0)
            return false;

        var deck = Owner.Deck.Cards;
        var materials = recipes.ToDictionary(r => r.RewardCard.Id, recipe =>
        {
            var slots = RecipeMaterialMatcher.Assign(recipe.Ingredients.Count, deck.Count,
                (slot, card) => ShaZhaoRecipeSystem.MatchesIngredient(recipe.Ingredients[slot], deck[card]));
            return string.Join("\n\n", recipe.Ingredients.Select((ingredient, index) =>
            {
                var card = slots[index];
                var line = Text(card < 0 ? "missing" : "matched");
                line.Add("Requirement", ingredient.Prompt.GetFormattedText());
                if (card >= 0)
                    line.Add("Card", deck[card].Title);
                return line.GetFormattedText();
            }));
        });

        var prompt = RecipeMaterialsPanel.Attach(Text("choose"), materials);
        await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(),
            recipes.Select(r => r.RewardCard).ToList(), Owner,
            new CardSelectorPrefs(prompt, 1) { Cancelable = true, RequireManualConfirmation = true });
        return false;
    }

    private LocString Text(string key) => new("rest_site_ui", OptionId + "." + key);
}
