using System.Reflection;
using GuZhenRen.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using STS2RitsuLib.Patching.Models;

namespace GuZhenRen.Patches;

public sealed class CunGuangYinSmithPatch : IPatchMethod
{
    private static readonly PropertyInfo OwnerProperty =
        typeof(RestSiteOption).GetProperty(
            "Owner",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static readonly FieldInfo SelectionField =
        AccessTools.Field(typeof(SmithRestSiteOption), "_selection");

    public static string PatchId => "cun-guang-yin-extra-smith";

    public static string Description => "Cun Guang Yin upgrades one additional card at rest sites.";

    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new ModPatchTarget(
            typeof(SmithRestSiteOption),
            nameof(SmithRestSiteOption.OnSelect),
            Type.EmptyTypes)
    ];

    public static bool Prefix(SmithRestSiteOption __instance, ref Task<bool> __result)
    {
        if (OwnerProperty.GetValue(__instance) is not Player owner
            || owner.GetRelic<CunGuangYin>() is null)
        {
            return true;
        }

        __result = SelectCards(__instance, owner);
        return false;
    }

    private static async Task<bool> SelectCards(SmithRestSiteOption option, Player owner)
    {
        var count = Math.Min(2, owner.Deck.UpgradableCardCount);
        if (count == 0)
        {
            return false;
        }

        var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, count)
        {
            Cancelable = true,
            RequireManualConfirmation = true
        };
        var selection = (await CardSelectCmd.FromDeckForUpgrade(owner, prefs)).ToList();
        SelectionField.SetValue(option, selection);
        if (selection.Count == 0)
        {
            return false;
        }

        foreach (var card in selection)
        {
            CardCmd.Upgrade(card, CardPreviewStyle.None);
        }

        await Hook.AfterRestSiteSmith(owner.RunState, owner);
        return true;
    }
}
