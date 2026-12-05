using GuZhenRen.CardPools;
using GuZhenRen.Cards;
using GuZhenRen.Powers;
using GuZhenRen.Tags;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaFlameMantle()
    : AbstractShaZhaoCard(2, CardType.Skill, CardRarity.Token, TargetType.Self, false)
{
    public override bool GainsBlock => true;
    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/YangMangBeiHuoYi.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.YanDao];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(18, ValueProp.Move), new PowerVar<FenShaoPower>(3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, DynamicVars.Block.Props, cardPlay, false);
        await PowerCmd.Apply<LangYaFlameMantlePower>(context, Owner.Creature,
            DynamicVars["FenShaoPower"].BaseValue, Owner.Creature, this);
    }
}
