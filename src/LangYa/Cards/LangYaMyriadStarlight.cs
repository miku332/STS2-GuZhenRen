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
public sealed class LangYaMyriadStarlight()
    : AbstractShaZhaoCard(1, CardType.Power, CardRarity.Token, TargetType.Self, false)
{
    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/WanXingFeiYing.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.ZhiDao];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<NianPower>(3), new PowerVar<LangYaStarlightPower>(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NianPower>(context, Owner.Creature,
            DynamicVars["NianPower"].BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<LangYaStarlightPower>(context, Owner.Creature, 1, Owner.Creature, this);
    }
}
