using GuZhenRen.CardPools;
using GuZhenRen.Cards;
using GuZhenRen.Tags;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaMyriadSelfGiantHand()
    : AbstractShaZhaoCard(2, CardType.Attack, CardRarity.Token, TargetType.AllEnemies, false)
{
    private const int BaseDamage = 32;
    private const int StrengthMultiplier = 4;

    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/WanWoDaShouYin.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.LiDao];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        ModCardVars.ComputedDamage("CalculatedDamage", BaseDamage,
            static (card, _) =>
            {
                var strength = card?.Owner?.Creature.GetPowerAmount<StrengthPower>() ?? 0;
                // The standard attack pipeline adds the remaining one share of Strength.
                return BaseDamage + strength * (StrengthMultiplier - 1);
            }, ValueProp.Move),
        new DynamicVar("StrengthMultiplier", StrengthMultiplier)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = CombatState ?? throw new InvalidOperationException("This card requires combat.");
        await DamageCmd.Attack(DynamicVars.GetComputedValue("CalculatedDamage"))
            .FromCard(this)
            .TargetingAllOpponents(combat)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
    }
}
