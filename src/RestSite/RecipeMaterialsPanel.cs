using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace GuZhenRen.RestSite;

[HarmonyPatch]
internal static class RecipeMaterialsPanel
{
    private const string PanelName = "GuZhenRenRecipeMaterials";
    private const float GridWidthFraction = 0.77f;
    private static readonly ConditionalWeakTable<LocString, IReadOnlyDictionary<ModelId, string>> Materials = new();
    private static readonly System.Reflection.FieldInfo Prefs = AccessTools.Field(typeof(NSimpleCardSelectScreen), "_prefs");
    private static readonly System.Reflection.FieldInfo Selected = AccessTools.Field(typeof(NSimpleCardSelectScreen), "_selectedCards");

    public static LocString Attach(LocString prompt, IReadOnlyDictionary<ModelId, string> materials)
    {
        Materials.Add(prompt, materials);
        return prompt;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NSimpleCardSelectScreen), nameof(NSimpleCardSelectScreen._Ready))]
    private static void ReservePanelSpace(NSimpleCardSelectScreen __instance)
    {
        if (Prefs.GetValue(__instance) is CardSelectorPrefs prefs && Materials.TryGetValue(prefs.Prompt, out _)
            && __instance.GetNodeOrNull<NCardGrid>("%CardGrid") is { } grid)
        {
            // Keep the native scroll viewport and its fading edges at full height.
            grid.SetAnchorAndOffset(Side.Right, GridWidthFraction, -42);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSimpleCardSelectScreen), nameof(NSimpleCardSelectScreen._Ready))]
    private static void AddPanel(NSimpleCardSelectScreen __instance)
    {
        if (Prefs.GetValue(__instance) is not CardSelectorPrefs prefs || !Materials.TryGetValue(prefs.Prompt, out _))
            return;

        var panel = new Panel { Name = PanelName, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("18272eee"), BorderColor = new Color("56737d"),
            BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10
        });
        __instance.AddChild(panel);
        var content = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 18);
        panel.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        content.OffsetLeft = 22;
        content.OffsetRight = -22;
        content.OffsetTop = 21;
        content.OffsetBottom = -21;
        content.AddChild(CreateLabel("Heading", Text("materials_title"), 30));
        content.AddChild(CreateLabel("Recipe", "", 26));
        content.AddChild(CreateLabel("Requirements", Text("materials_hint"), 22));

        var viewport = __instance.GetViewport();
        viewport.SizeChanged += Arrange;
        panel.TreeExiting += () => viewport.SizeChanged -= Arrange;
        Callable.From(Arrange).CallDeferred();

        void Arrange()
        {
            if (!GodotObject.IsInstanceValid(panel) || !panel.IsInsideTree())
                return;
            var view = __instance.GetViewportRect();
            var panelWidth = view.Size.X * (1 - GridWidthFraction);
            panel.GlobalPosition = new Vector2(view.End.X - panelWidth - 28, view.Position.Y + view.Size.Y * 0.22f);
            panel.Size = new Vector2(panelWidth, view.Size.Y * 0.47f);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NSimpleCardSelectScreen), "OnCardClicked", typeof(CardModel))]
    private static void ShowSelectedMaterials(NSimpleCardSelectScreen __instance)
    {
        if (__instance.GetNodeOrNull<Panel>(PanelName) is not { } panel || Prefs.GetValue(__instance) is not CardSelectorPrefs prefs
            || !Materials.TryGetValue(prefs.Prompt, out var materials))
            return;

        var card = (Selected.GetValue(__instance) as HashSet<CardModel>)?.FirstOrDefault();
        var content = panel.GetChild<VBoxContainer>(0);
        content.GetNode<Label>("Recipe").Text = card?.Title ?? "";
        content.GetNode<Label>("Requirements").Text = card is not null && materials.TryGetValue(card.Id, out var details)
            ? details : Text("materials_hint");
    }

    private static Label CreateLabel(string name, string text, int size)
    {
        var label = new Label { Name = name, Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static string Text(string key) => new LocString("rest_site_ui", "GU_ZHEN_REN_RECIPE_PREVIEW." + key).GetFormattedText();
}
