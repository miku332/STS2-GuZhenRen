using GuZhenRen.CardPools;
using GuZhenRen.Cards;
using GuZhenRen.Powers;
using GuZhenRen.Tags;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaAnQiSha : AnQiSha
{
    protected override int BaseStrikeDamage => 11;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaJianHenSuoMing() : JianHenSuoMing(1);

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaWuZhiQuanXinJian : WuZhiQuanXinJian
{
    protected override int BaseStrikeDamage => 10;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaShangFangJieWa : ShangFangJieWa
{
    protected override int StrengthMultiplier => 4;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaWanWo : WanWo
{
    protected override int BonusShadows => 1;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaLuanFangHunXiangWu : LuanFangHunXiangWu
{
    protected override decimal BaseChance => 60m;
}

[RegisterModelCapability]
[RegisterDefaultModelCapability(typeof(LangYaLuanFangHunXiangWu))]
public sealed class LangYaLuanFangHunXiangWuPlayResultCapability : CardCapability, ICardPlayResultContributor
{
    public PileType? GetResultPileTypeForCardPlay(CardModel card) => PileType.Exhaust;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaRanNianFeiShi : RanNianFeiShi
{
    protected override int Burn => 5;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaXingXiuQiPan() : XingXiuQiPan(0);

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaXueJianLeng : XueJianLeng
{
    protected override int ColdBloodTurns => 6;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaXuePiaoLiu() : XuePiaoLiu(0);

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaZhuMoBang() : ZhuMoBang(0);

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaNiePanHuo : NiePanHuo
{
    protected override int HealPercent => 30;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaZhuiMingHuo() : ZhuiMingHuo(1);

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaAngryBird : AngryBird
{
    protected override int Burn => 21;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaSanShiSanTianGuang : SanShiSanTianGuang
{
    protected override int BaseStrikeDamage => 6;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaJianMianCengXiangShi()
    : AbstractShaZhaoCard(1, CardType.Skill, CardRarity.Token, TargetType.AllEnemies, false)
{
    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/JianMianCengXiangShi.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.BianHuaDao];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HaoYouPower>(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (var enemy in CombatState!.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<HaoYouPower>(choiceContext, enemy,
                DynamicVars["HaoYouPower"].BaseValue, Owner.Creature, this);
        }
    }
}
