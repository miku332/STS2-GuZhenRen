using Godot;
using GuZhenRen.RestSite;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace GuZhenRen.LangYa;

internal static class InheritanceConfirmation
{
    public static Task<bool> Show(RouteCards route) => RestSiteConfirmation.Show(
        Text("compare_body"), Text("compare_title"), Text("compare_back"), Text("compare_confirm"),
        configure: popup => AddCardComparison(popup, route));

    private static void AddCardComparison(NGenericPopup popup, RouteCards route)
    {
        var original = AddCard(popup, "LangYaOriginalPreview", route.Original);
        var revision = AddCard(popup, "LangYaRevisionPreview", route.Revision);
        if (original is null || revision is null)
            return;

        var dialog = popup.GetNode<NVerticalPopup>("VerticalPopup");
        var viewport = popup.GetViewport();
        viewport.SizeChanged += Layout;
        popup.TreeExiting += () => viewport.SizeChanged -= Layout;
        dialog.Resized += Layout;
        Callable.From(Layout).CallDeferred();

        void Layout()
        {
            if (!GodotObject.IsInstanceValid(popup) || !popup.IsInsideTree())
                return;

            var size = popup.GetViewportRect().Size;
            var dialogRect = dialog.GetGlobalRect();
            var leftWidth = dialogRect.Position.X;
            var rightWidth = size.X - dialogRect.End.X;
            var cardSize = original.Size;

            const float margin = 24;
            var available = Mathf.Min(leftWidth, rightWidth) - 2 * margin;
            if (available >= cardSize.X * 0.65f)
            {
                var scale = Mathf.Min(1.15f, Mathf.Min(available / cardSize.X, (size.Y - 2 * margin) / cardSize.Y));
                Place(original, new Vector2(leftWidth / 2, size.Y / 2), scale);
                Place(revision, new Vector2(size.X - rightWidth / 2, size.Y / 2), scale);
                return;
            }

            // A narrow layout uses the free space above or below the dialog.
            var top = dialogRect.Position.Y;
            var bottom = size.Y - dialogRect.End.Y;
            var rowHeight = Mathf.Max(top, bottom);
            var rowY = top >= bottom ? top / 2 : size.Y - bottom / 2;
            var rowScale = Mathf.Max(0.1f, Mathf.Min(1, Mathf.Min((rowHeight - margin) / cardSize.Y,
                (size.X - 3 * margin) / (2 * cardSize.X))));
            var halfGap = (cardSize.X * rowScale + margin) / 2;
            Place(original, new Vector2(size.X / 2 - halfGap, rowY), rowScale);
            Place(revision, new Vector2(size.X / 2 + halfGap, rowY), rowScale);
        }

        void Place(NPreviewCardHolder holder, Vector2 center, float scale)
        {
            holder.SetCardScale(Vector2.One * scale);
            // The native preview holder draws its card around the holder's origin.
            holder.GlobalPosition = center;
        }
    }

    private static NPreviewCardHolder? AddCard(NGenericPopup popup, string name, CardModel model)
    {
        if (NCard.Create(model) is not { } card
            || NPreviewCardHolder.Create(card, showHoverTips: true, scaleOnHover: false) is not { } holder)
            return null;
        holder.Name = name;
        popup.AddChild(holder);
        holder.Size = NCard.defaultSize;
        holder.SetClickable(false);
        card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
        return holder;
    }

    private static LocString Text(string key) => new("rest_site_ui", "LANG_YA_INHERITANCE." + key);
}
