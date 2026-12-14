// Run with dotnet run --project tools/TemporaryHpCheck
using GuZhenRen.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;

var power = new TemporaryHpPower { Amount = 5 };
decimal Calc(int damage, DamagePreviewTiming timing = DamagePreviewTiming.None,
    ValueProp props = ValueProp.Move, Creature? target = null) =>
    power.ModifyHpLostAfterOstyLate(target ?? power.Owner, damage, props, null, null, timing);

async Task Hit(int damage, int expectedLoss, int remaining, int block = 0,
    ValueProp props = ValueProp.Move, int? preliminary = null)
{
    var unblocked = Math.Max(0, damage - block);
    var flashes = power.Flashes;
    var before = power.Amount;
    // CreatureCmd computes the hit twice around BeforeDamageReceived.
    Calc(preliminary ?? unblocked, props: props);
    var loss = Calc(unblocked, props: props);
    if (power.Amount != before) throw new Exception("Spent temporary HP during calculation");
    if (loss != unblocked) await power.AfterModifyingHpLostAfterOsty();
    if (loss != expectedLoss || remaining != power.Amount ||
        power.Flashes != flashes + (loss == unblocked ? 0 : 1))
        throw new Exception($"Damage {damage}: lost {loss}, remaining {power.Amount}, expected {expectedLoss}/{remaining}");
}

await Hit(3, 0, 2);
await Hit(6, 4, 0);
power.Amount = 5;
await Hit(3, 0, 5, block: 3, preliminary: 3);
await Hit(3, 3, 5, props: ValueProp.Unblockable);
if (Calc(3, target: new Creature()) != 3 ||
    Calc(3, DamagePreviewTiming.Immediate) != 0 ||
    Calc(7, DamagePreviewTiming.Poison) != 2 || power.Amount != 5)
    throw new Exception("Preview or unrelated target changed temporary HP");
await Hit(5, 0, 3, block: 3, preliminary: 4);
await Hit(1, 0, 2);
await Hit(2, 0, 0);
await Hit(1, 1, 0);
Console.WriteLine("PASS: #3, block, unblockable, other creature, previews, recomputation, multi-hit");
