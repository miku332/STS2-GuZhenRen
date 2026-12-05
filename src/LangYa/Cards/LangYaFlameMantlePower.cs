using GuZhenRen.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterPower]
public sealed class LangYaFlameMantlePower : ModPowerTemplate
{
    private bool _triggered;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => new(
        IconPath: "res://GuZhenRen/images/powers/YangMangBeiHuoYiPower.png",
        BigIconPath: "res://GuZhenRen/images/powers/YangMangBeiHuoYiPower_p.png");

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_triggered || target != Owner || dealer is null || dealer.IsDead
            || dealer.Side == Owner.Side || (props & ValueProp.Move) == 0
            || (props & ValueProp.Unpowered) != 0)
            return;
        _triggered = true;
        Flash();
        await PowerCmd.Apply<FenShaoPower>(context, dealer, Amount, Owner, null);
        await PowerCmd.Remove(this);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player == Owner.Player)
            await PowerCmd.Remove(this);
    }
}
