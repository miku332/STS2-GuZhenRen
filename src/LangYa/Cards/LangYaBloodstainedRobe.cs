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

using STS2RitsuLib.Cards.DynamicVars;

namespace GuZhenRen.LangYa.Cards;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaBloodstainedRobe()
    : AbstractShaZhaoCard(0, CardType.Skill, CardRarity.Token, TargetType.Self, false)
{
    public override bool GainsBlock => true;
    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/XueRanZhengPao.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.XueDao];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HpLoss", 1),
        ModCardVars.ComputedBlock("Block", 6, static card =>
        {
            var creature = card?.Owner?.Creature;
            var missing = creature is null ? 0 : creature.MaxHp - creature.CurrentHp;
            return Math.Min(18, 6 + Math.Floor(Math.Max(0, missing) / 2m));
        })
    ];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        var block = DynamicVars.GetComputedValue("Block");
        await CreatureCmd.Damage(context, creature, DynamicVars["HpLoss"].BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered, creature, this);
        if (!creature.IsDead)
            await CreatureCmd.GainBlock(creature, block, ValueProp.Move, cardPlay);
    }
}
