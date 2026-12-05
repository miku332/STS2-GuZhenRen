using GuZhenRen.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterPower]
public sealed class LangYaStarlightPower : ModPowerTemplate
{
    private int _ownerTurns;
    private int _paidThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override PowerAssetProfile AssetProfile => new(
        IconPath: "res://GuZhenRen/images/powers/WanXingFeiYingPower.png",
        BigIconPath: "res://GuZhenRen/images/powers/WanXingFeiYingPower_p.png");

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player)
            return;
        _paidThisTurn = 0;
        if (++_ownerTurns > 2)
            await PowerCmd.Remove(this);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (_ownerTurns is < 1 or > 2 || _paidThisTurn >= 2 || cardPlay.IsAutoPlay || cardPlay.PlayIndex != 0
            || cardPlay.Card.Owner.Creature != Owner)
            return;
        _paidThisTurn++;
        Flash();
        await PowerCmd.Apply<NianPower>(context, Owner, 1, Owner, cardPlay.Card);
    }
}
