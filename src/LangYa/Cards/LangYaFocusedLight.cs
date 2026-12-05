using GuZhenRen.CardPools;
using GuZhenRen.Cards;
using GuZhenRen.Tags;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaFocusedLight()
    : AbstractShaZhaoCard(0, CardType.Skill, CardRarity.Token, TargetType.AnyEnemy, false)
{
    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/TianPuGuangHe.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.GuangDao];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<LangYaFocusedLightPower>(2)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [..base.AdditionalHoverTips, HoverTipFactory.FromPower<LangYaFocusedLightPower>(2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Target is { } target)
            await PowerCmd.Apply<LangYaFocusedLightPower>(context, target,
                DynamicVars["LangYaFocusedLightPower"].BaseValue, Owner.Creature, this);
    }
}

[RegisterPower]
public sealed class LangYaFocusedLightPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => new(
        IconPath: "res://GuZhenRen/images/powers/TaiGuRongYaoZhiGuangPower.png",
        BigIconPath: "res://GuZhenRen/images/powers/TaiGuRongYaoZhiGuangPower_p.png");

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer?.Player is null || cardSource is not { Type: CardType.Attack }
            || result.UnblockedDamage <= 0 || Owner.IsDead
            || !GuZhenRenTagRules.HasEffectiveTag(cardSource, GuZhenRenTags.GuangDao))
            return;

        var repeats = Amount;
        Flash();
        await PowerCmd.Remove(this);
        for (var i = 0; i < repeats && !target.IsDead; i++)
            await CreatureCmd.Damage(context, target, result.UnblockedDamage, ValueProp.Unpowered, dealer, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player)
            await PowerCmd.Remove(this);
    }
}
