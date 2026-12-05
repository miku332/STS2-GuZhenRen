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
public sealed class LangYaTripleSwordWave()
    : AbstractShaZhaoCard(2, CardType.Attack, CardRarity.Token, TargetType.AllEnemies, false)
{
    public override CardAssetProfile AssetProfile =>
        new(PortraitPath: "res://GuZhenRen/images/cards/JianLangSanDie.png");

    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.JianDao];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, ValueProp.Move),
        new PowerVar<JianHenPower>(5)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = CombatState ?? throw new InvalidOperationException("This card requires combat.");
        foreach (var enemy in combat.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<JianHenPower>(choiceContext, enemy,
                DynamicVars["JianHenPower"].BaseValue, Owner.Creature, this);
        }

        for (var wave = 0; wave < 3 && combat.HittableEnemies.Any(); wave++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this)
                .TargetingAllOpponents(combat)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
    }
}
