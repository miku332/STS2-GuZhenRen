using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using GuZhenRen.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

namespace GuZhenRen.Patches;

public sealed class KillerMoveRelicRowPatch : IPatchMethod
{
    private const string RecipeRowName = "GuZhenRenKillerMoveRelicRow";
    private const string RecipeToggleName = "GuZhenRenRecipeToggle";
    private static bool _collapsed;

    private static readonly ConditionalWeakTable<NRelicInventory, object>
        ResizeSubscriptions = new();

    private static readonly MethodInfo? UpdateNavigationMethod =
        typeof(NRelicInventory).GetMethod(
            "UpdateNavigation",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    public static string PatchId => "killer-move-relic-row";

    public static string Description =>
        "Displays killer move recipe relics on a dedicated row.";

    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new ModPatchTarget(
            typeof(NRelicInventory),
            nameof(NRelicInventory.Initialize),
            [typeof(RunState)]),
        new ModPatchTarget(
            typeof(NRelicInventory),
            "OnRelicObtained",
            [typeof(RelicModel)]),
        new ModPatchTarget(
            typeof(NRelicInventory),
            "OnRelicRemoved",
            [typeof(RelicModel)])
    ];

    public static void Prefix(NRelicInventory __instance)
    {
        RestoreVanillaLayout(__instance);
    }

    public static void Postfix(NRelicInventory __instance)
    {
        ApplyRecipeLayout(__instance);
    }

    private static void RestoreVanillaLayout(NRelicInventory inventory)
    {
        var row = FindRecipeRow(inventory);
        var toggle = FindToggle(inventory);
        if (row is null && toggle is null)
        {
            return;
        }

        foreach (var holder in inventory.RelicNodes)
        {
            if (holder.GetParent() != inventory)
            {
                holder.Reparent(inventory, keepGlobalTransform: false);
            }
        }

        if (row is not null)
        {
            inventory.RemoveChild(row);
            row.QueueFree();
        }
        if (toggle is not null)
        {
            inventory.RemoveChild(toggle);
            toggle.QueueFree();
        }

        for (var i = 0; i < inventory.RelicNodes.Count; i++)
        {
            inventory.MoveChild(inventory.RelicNodes[i], i);
        }
    }

    private static void ApplyRecipeLayout(NRelicInventory inventory)
    {
        var recipeHolders = inventory.RelicNodes
            .Where(static holder => holder.Relic.Model is AbstractRecipeRelic)
            .ToList();
        if (recipeHolders.Count == 0)
        {
            UpdateNavigationMethod?.Invoke(inventory, null);
            return;
        }

        var normalHolders = inventory.RelicNodes
            .Where(static holder => holder.Relic.Model is not AbstractRecipeRelic)
            .ToList();
        var row = new HFlowContainer
        {
            Name = RecipeRowName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin
        };
        row.AddThemeConstantOverride(
            "h_separation",
            inventory.GetThemeConstant("h_separation"));
        row.AddThemeConstantOverride(
            "v_separation",
            inventory.GetThemeConstant("v_separation"));

        inventory.AddChild(row);
        var toggle = new Button
        {
            Name = RecipeToggleName,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            FocusMode = Control.FocusModeEnum.All,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        inventory.AddChild(toggle);
        foreach (var holder in recipeHolders)
        {
            holder.Reparent(row, keepGlobalTransform: false);
        }

        for (var i = 0; i < normalHolders.Count; i++)
        {
            inventory.MoveChild(normalHolders[i], i);
        }

        inventory.MoveChild(toggle, normalHolders.Count);
        inventory.MoveChild(row, normalHolders.Count + 1);
        for (var i = 0; i < recipeHolders.Count; i++)
        {
            row.MoveChild(recipeHolders[i], i);
        }

        RefreshToggle(inventory, row, toggle, recipeHolders.Count);
        toggle.Pressed += () =>
        {
            _collapsed = !_collapsed;
            RefreshToggle(inventory, row, toggle, recipeHolders.Count);
            toggle.GrabFocus();
        };
        EnsureResizeSubscription(inventory);
        UpdateRecipeRowWidth(inventory);
        Callable.From(() => UpdateRecipeRowWidth(inventory)).CallDeferred();
        UpdateNavigationMethod?.Invoke(inventory, null);
    }

    private static void EnsureResizeSubscription(NRelicInventory inventory)
    {
        if (ResizeSubscriptions.TryGetValue(inventory, out _))
        {
            return;
        }

        ResizeSubscriptions.Add(inventory, new object());
        inventory.Resized += () => UpdateRecipeRowWidth(inventory);
    }

    private static void UpdateRecipeRowWidth(NRelicInventory inventory)
    {
        if (!GodotObject.IsInstanceValid(inventory)
            || FindRecipeRow(inventory) is not { } row)
        {
            return;
        }

        var availableWidth = inventory.Size.X;
        if (availableWidth <= 0f
            && inventory.GetParent() is Control parent)
        {
            availableWidth = parent.Size.X;
        }

        if (availableWidth > 0f)
        {
            row.CustomMinimumSize = new Vector2(availableWidth, 0f);
        }
    }

    private static HFlowContainer? FindRecipeRow(NRelicInventory inventory) =>
        inventory.GetNodeOrNull<HFlowContainer>(RecipeRowName);

    private static Button? FindToggle(NRelicInventory inventory) =>
        inventory.GetNodeOrNull<Button>(RecipeToggleName);

    private static void RefreshToggle(NRelicInventory inventory, HFlowContainer row, Button button, int count)
    {
        row.Visible = !_collapsed;
        var label = new LocString("gameplay_ui", _collapsed
            ? "GU_ZHEN_REN_RECIPE_ROW.show" : "GU_ZHEN_REN_RECIPE_ROW.hide");
        label.Add("Count", count);
        button.Text = label.GetFormattedText();
        button.TooltipText = new LocString("gameplay_ui", "GU_ZHEN_REN_RECIPE_ROW.description").GetFormattedText();
        UpdateNavigationMethod?.Invoke(inventory, null);
    }

    [HarmonyPatch(typeof(NRelicInventory), "UpdateNavigation")]
    private static class VisibleRelicNavigation
    {
        private static void Postfix(NRelicInventory __instance)
        {
            if (FindToggle(__instance) is not { } toggle || !toggle.IsVisibleInTree())
                return;

            var visible = __instance.RelicNodes.Where(holder => holder.IsVisibleInTree()).ToArray();
            var controls = new List<Control>();
            controls.AddRange(visible.Where(holder => holder.Relic.Model is not AbstractRecipeRelic));
            controls.Add(toggle);
            controls.AddRange(visible.Where(holder => holder.Relic.Model is AbstractRecipeRelic));

            for (var i = 0; i < controls.Count; i++)
            {
                var control = controls[i];
                control.FocusNeighborLeft = controls[(i + controls.Count - 1) % controls.Count].GetPath();
                control.FocusNeighborRight = controls[(i + 1) % controls.Count].GetPath();
            }

            if (visible.FirstOrDefault() is { } neighbor)
            {
                toggle.FocusNeighborTop = neighbor.FocusNeighborTop;
                toggle.FocusNeighborBottom = neighbor.FocusNeighborBottom;
            }
        }
    }
}
