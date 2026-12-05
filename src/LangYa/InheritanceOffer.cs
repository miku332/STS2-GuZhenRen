using GuZhenRen.Cards;
using GuZhenRen.LangYa.Cards;
using GuZhenRen.Relics;
using GuZhenRen.Systems;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace GuZhenRen.LangYa;

internal sealed record InheritanceOffer(RouteCards RevisionPath)
{
    public AbstractRecipeRelic Recipe => RevisionPath.Recipe;
    public CardModel Original => RevisionPath.Original;
    public CardModel? Core => RevisionPath.Core;
    public InheritanceRoute Route => RevisionPath.Route;

    private static InheritanceOffer[] Catalogue() =>
    [
        WithRevision(RouteCards.Sword),
        Additional<RecipeAnQiSha, LangYaAnQiSha>(ModelDb.Card<FeiJian>()),
        Additional<RecipeJianHenSuoMing, LangYaJianHenSuoMing>(ModelDb.Card<FeiJian>()),
        Additional<RecipeWuZhiQuanXinJian, LangYaWuZhiQuanXinJian>(ModelDb.Card<HuiJian>()),
        WithRevision(RouteCards.Strength),
        Additional<RecipeShangFangJieWa, LangYaShangFangJieWa>(ModelDb.Card<HengChongZhiZhuangGu>()),
        Additional<RecipeWanWo, LangYaWanWo>(ModelDb.Card<WoLi>()),
        WithRevision(RouteCards.Wisdom),
        Additional<RecipeLuanFangHunXiangWu, LangYaLuanFangHunXiangWu>(ModelDb.Card<SheXinGu>()),
        Additional<RecipeRanNianFeiShi, LangYaRanNianFeiShi>(ModelDb.Card<JinGangNian>()),
        Additional<RecipeXingXiuQiPan, LangYaXingXiuQiPan>(null),
        WithRevision(RouteCards.Blood),
        Additional<RecipeXueJianLeng, LangYaXueJianLeng>(ModelDb.Card<LengXue>()),
        Additional<RecipeXuePiaoLiu, LangYaXuePiaoLiu>(ModelDb.Card<XueZouGu>()),
        Additional<RecipeZhuMoBang, LangYaZhuMoBang>(ModelDb.Card<XueYuan>()),
        WithRevision(RouteCards.Fire),
        Additional<RecipeNiePanHuo, LangYaNiePanHuo>(ModelDb.Card<YuHuo>()),
        Additional<RecipeZhuiMingHuo, LangYaZhuiMingHuo>(ModelDb.Card<LiaoYuanHuo>()),
        Additional<RecipeAngryBird, LangYaAngryBird>(ModelDb.Card<RongYanZhaLieGu>()),
        WithRevision(RouteCards.Light),
        Additional<RecipeSanShiSanTianGuang, LangYaSanShiSanTianGuang>(ModelDb.Card<JiangHeRiXiaGu>()),
        WithRevision(RouteCards.Transformation),
        Additional<RecipeJianMianCengXiangShi, LangYaJianMianCengXiangShi>(ModelDb.Card<TaiDuGu>())
    ];

    public static InheritanceOffer[] Available(Player player) => Catalogue().Where(offer => offer.CanClaim(player)).ToArray();

    public static InheritanceOffer? Selected(InheritanceState state)
    {
        if (RouteCards.Get(state.Route) is { } path)
            return WithRevision(path);
        return state.Route == InheritanceRoute.OriginalRecipe
            ? Catalogue().FirstOrDefault(offer => offer.Recipe.Id.Entry == state.ChosenRecipeId)
            : null;
    }

    public AbstractRecipeRelic? OwnedRecipe(Player player) =>
        player.Relics.OfType<AbstractRecipeRelic>().FirstOrDefault(relic => relic.Id == Recipe.Id);

    private bool CanClaim(Player player) => OwnedRecipe(player)?.IsCrafted != true
        || (LangYaRevisionSettings.Enabled && player.Deck.Cards.Any(card => card.Id == Original.Id));

    public bool CanBuy(Player player) => Core is { } core and not AbstractBenMingGuCard && OwnedRecipe(player)?.IsCrafted == false
        && !player.Deck.Cards.Any(card => card.Id == core.Id);

    private static InheritanceOffer WithRevision(RouteCards path) => new(path);

    private static InheritanceOffer Additional<TRecipe, TRevision>(CardModel? core)
        where TRecipe : AbstractRecipeRelic
        where TRevision : CardModel
    {
        var recipe = ModelDb.Relic<TRecipe>();
        return WithRevision(new RouteCards(InheritanceRoute.OriginalRecipe, recipe.RewardCard,
            ModelDb.Card<TRevision>(), core, recipe));
    }
}
