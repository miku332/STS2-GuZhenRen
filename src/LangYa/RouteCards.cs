using GuZhenRen.Cards;
using GuZhenRen.Relics;
using GuZhenRen.LangYa.Cards;
using MegaCrit.Sts2.Core.Models;

namespace GuZhenRen.LangYa;

internal sealed record RouteCards(
    InheritanceRoute Route, CardModel Original, CardModel Revision, CardModel? Core, AbstractRecipeRelic Recipe)
{
    public static RouteCards? ForSelection(InheritanceState state) => InheritanceOffer.Selected(state)?.RevisionPath;

    public static RouteCards Sword => new(InheritanceRoute.Sword,
        ModelDb.Card<JianLangSanDie>(), ModelDb.Card<LangYaTripleSwordWave>(),
        ModelDb.Card<LangJian>(), ModelDb.Relic<RecipeJianLangSanDie>());

    public static RouteCards Strength => new(InheritanceRoute.Strength,
        ModelDb.Card<WanWoDaShouYin>(), ModelDb.Card<LangYaMyriadSelfGiantHand>(),
        ModelDb.Card<BaShan>(), ModelDb.Relic<RecipeWanWoDaShouYin>());

    public static RouteCards Wisdom => new(InheritanceRoute.Wisdom,
        ModelDb.Card<WanXingFeiYing>(), ModelDb.Card<LangYaMyriadStarlight>(),
        ModelDb.Card<XingNianGu>(), ModelDb.Relic<RecipeWanXingFeiYing>());

    public static RouteCards Blood => new(InheritanceRoute.Blood,
        ModelDb.Card<XueRanZhengPao>(), ModelDb.Card<LangYaBloodstainedRobe>(),
        ModelDb.Card<XueMuTianHuaGu>(), ModelDb.Relic<RecipeXueRanZhengPao>());

    public static RouteCards Fire => new(InheritanceRoute.Fire,
        ModelDb.Card<YangMangBeiHuoYi>(), ModelDb.Card<LangYaFlameMantle>(),
        ModelDb.Card<YanZhouGu>(), ModelDb.Relic<RecipeYangMangBeiHuoYi>());

    public static RouteCards Light => new(InheritanceRoute.Light,
        ModelDb.Card<TianPuGuangHe>(), ModelDb.Card<LangYaFocusedLight>(),
        ModelDb.Card<TaiGuangGu>(), ModelDb.Relic<RecipeTianPuGuangHe>());

    public static RouteCards Transformation => new(InheritanceRoute.Transformation,
        ModelDb.Card<WanWuDaTongBian>(), ModelDb.Card<LangYaSelectiveTransformation>(),
        ModelDb.Card<BianTong>(), ModelDb.Relic<RecipeWanWuDaTongBian>());

    public static RouteCards? Get(InheritanceRoute route) => route switch
    {
        InheritanceRoute.Sword => Sword,
        InheritanceRoute.Strength => Strength,
        InheritanceRoute.Wisdom => Wisdom,
        InheritanceRoute.Blood => Blood,
        InheritanceRoute.Fire => Fire,
        InheritanceRoute.Light => Light,
        InheritanceRoute.Transformation => Transformation,
        _ => null
    };

}
