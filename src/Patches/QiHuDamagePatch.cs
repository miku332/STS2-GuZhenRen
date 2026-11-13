using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Patching.Models;

namespace GuZhenRen.Patches;

public sealed class QiHuDamagePatch : IPatchMethod
{
    public static string PatchId => "qi_hu_damage_redirection";

    public static string Description =>
        "Qi Hu redirects damage from Long Gong to the Qi Wall";

    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new ModPatchTarget(
            typeof(CreatureCmd),
            nameof(CreatureCmd.Damage),
            [
                typeof(PlayerChoiceContext),
                typeof(IEnumerable<DamageTargetData>),
                typeof(decimal),
                typeof(ValueProp),
                typeof(Creature),
                typeof(CardModel),
                typeof(CardPlay),
                typeof(ModifyDamageHookType)
            ])
    ];

    public static void Prefix(ref IEnumerable<DamageTargetData>? targetData)
    {
        if (targetData is null)
        {
            return;
        }

        var originalTargets = targetData.ToList();
        var redirectedTargets = new List<DamageTargetData>(originalTargets.Count);
        var changed = false;

        foreach (var data in originalTargets)
        {
            if (QiHuState.TryRedirectDamage(data.target, out var redirectedTarget))
            {
                changed = true;
            }

            var redirectedData = data;
            redirectedData.target = redirectedTarget;
            redirectedTargets.Add(redirectedData);
        }

        if (changed)
        {
            targetData = redirectedTargets;
        }
    }
}
