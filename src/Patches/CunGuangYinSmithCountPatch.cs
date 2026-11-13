using System.Reflection;
using GuZhenRen.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Patching.Models;

namespace GuZhenRen.Patches;

public sealed class CunGuangYinSmithCountPatch : IPatchMethod
{
    private static readonly PropertyInfo OwnerProperty =
        typeof(RestSiteOption).GetProperty(
            "Owner",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

    public static string PatchId => "cun-guang-yin-smith-count";

    public static string Description => "Cun Guang Yin makes rest-site smithing upgrade two cards.";

    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new ModPatchTarget(
            typeof(RestSiteOption),
            nameof(RestSiteOption.Description),
            Type.EmptyTypes,
            MethodType.Getter)
    ];

    public static bool Prefix(RestSiteOption __instance, ref LocString __result)
    {
        if (__instance is not SmithRestSiteOption
            || !__instance.IsEnabled
            || OwnerProperty.GetValue(__instance) is not Player player
            || player.GetRelic<CunGuangYin>() is null)
        {
            return true;
        }

        __result = new LocString("rest_site_ui", "GU_ZHEN_REN_CUN_GUANG_YIN_SMITH.description");
        __result.Add("Amount", Math.Min(2, player.Deck.UpgradableCardCount));
        return false;
    }
}
