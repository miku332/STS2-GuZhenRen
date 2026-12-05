using GuZhenRen.Cards;
using GuZhenRen.Relics;
using GuZhenRen.LangYa;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;

namespace GuZhenRen.Systems;

internal static class ShaZhaoRecipeSystem
{
    public static IEnumerable<AbstractRecipeRelic> GetAvailableRecipes(
        Player player) =>
        player.Relics
            .OfType<AbstractRecipeRelic>()
            .Where(static recipe => !recipe.IsCrafted);

    public static IEnumerable<AbstractRecipeRelic> GetCraftableRecipes(
        Player player) =>
        GetAvailableRecipes(player).Where(recipe => CanCraft(player, recipe));

    public static async Task<bool> TryCraft(Player player)
    {
        var recipes = GetCraftableRecipes(player).ToList();
        if (recipes.Count == 0)
        {
            return false;
        }

        var recipe = await SelectRecipe(player, recipes);
        if (recipe is null)
        {
            return false;
        }

        if (LangYaRevisionSettings.Enabled && InheritanceProgress.IsStoryWindow(player)
            && InheritanceProgress.Get(player) is { RevisionSpent: false } progress
            && RouteCards.ForSelection(progress) is { } route
            && route.Recipe.Id == recipe.Id)
        {
            return await LangYaRefinement.Craft(player, route, recipe);
        }

        var selectedIngredients = new List<CardModel>();
        for (var slot = 0; slot < recipe.Ingredients.Count; slot++)
        {
            var ingredient = recipe.Ingredients[slot];
            var nextSlot = slot + 1;
            var selection = await CardSelectCmd.FromDeckGeneric(
                player,
                new CardSelectorPrefs(ingredient.Prompt, 1)
                {
                    Cancelable = true,
                    RequireManualConfirmation = true
                },
                card => !selectedIngredients.Contains(card)
                    && MatchesIngredient(ingredient, card)
                    && CanFillRemainingSlots(recipe.Ingredients, nextSlot,
                        player.Deck.Cards.Where(other => other != card && !selectedIngredients.Contains(other)).ToArray()));
            var selected = selection.FirstOrDefault();
            if (selected is null)
            {
                return false;
            }

            selectedIngredients.Add(selected);
        }

        if (!CanCraftWithSelection(recipe, selectedIngredients))
        {
            return false;
        }

        using (AbstractBenMingGuCard.EnterSynthesisScope())
        {
            foreach (var ingredient in selectedIngredients)
            {
                await CardPileCmd.RemoveFromDeck(ingredient, showPreview: false);
            }
        }

        var reward = player.RunState.CreateCard(recipe.RewardCard, player);
        reward.FloorAddedToDeck = player.RunState.TotalFloor;
        if (LocalContext.IsMe(player))
        {
            SaveManager.Instance.MarkCardAsSeen(reward);
        }
        if (!player.DiscoveredCards.Contains(reward.Id))
        {
            player.DiscoveredCards.Add(reward.Id);
        }

        var result = await CardPileCmd.Add(
            reward,
            PileType.Deck,
            CardPilePosition.Bottom,
            recipe,
            false);
        if (!result.success)
        {
            Entry.Logger.Error(
                $"Failed to add crafted card {reward.Id.Entry} to the deck.");
            return false;
        }

        result.cardAdded.Pile?.InvokeCardAddFinished();
        recipe.IsCrafted = true;
        recipe.Flash();
        CardCmd.PreviewCardPileAdd([result], 2f);

        return true;
    }

    private static async Task<AbstractRecipeRelic?> SelectRecipe(
        Player player,
        IReadOnlyList<AbstractRecipeRelic> recipes)
    {
        var rewards = recipes.Select(recipe => recipe.RewardCard).ToList();
        var selected = (await CardSelectCmd.FromSimpleGrid(
            new BlockingPlayerChoiceContext(),
            rewards,
            player,
            new CardSelectorPrefs(
                new LocString("card_selection", "GU_ZHEN_REN_ASSEMBLE_CHOOSE_RECIPE"),
                1)
            {
                Cancelable = true,
                RequireManualConfirmation = true
            })).FirstOrDefault();

        return selected is null
            ? null
            : recipes.First(recipe => recipe.RewardCard.Id == selected.Id);
    }

    private static bool CanCraft(Player player, AbstractRecipeRelic recipe) =>
        MatchMaterials(recipe, player.Deck.Cards).All(index => index >= 0);

    internal static int[] MatchMaterials(AbstractRecipeRelic recipe, IReadOnlyList<CardModel> deck) =>
        RecipeMaterialMatcher.Assign(recipe.Ingredients.Count, deck.Count,
            (slot, card) => MatchesIngredient(recipe.Ingredients[slot], deck[card]));

    internal static bool CanFillRemainingSlots(IReadOnlyList<RecipeIngredient> ingredients,
        int nextSlot, IReadOnlyList<CardModel> deck) =>
        RecipeMaterialMatcher.Assign(ingredients.Count - nextSlot, deck.Count,
            (slot, card) => MatchesIngredient(ingredients[nextSlot + slot], deck[card])).All(index => index >= 0);

    private static bool CanCraftWithSelection(
        AbstractRecipeRelic recipe,
        IReadOnlyList<CardModel> selectedIngredients) =>
        selectedIngredients.Count == recipe.Ingredients.Count
        && recipe.Ingredients
            .Select((ingredient, index) =>
                MatchesIngredient(ingredient, selectedIngredients[index]))
            .All(static matches => matches);

    internal static bool MatchesIngredient(
        RecipeIngredient ingredient,
        CardModel card) =>
        ingredient.Matches(card)
        || card is FangWeiGu { IsUpgraded: true };
}
