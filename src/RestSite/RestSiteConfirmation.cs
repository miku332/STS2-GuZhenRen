using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace GuZhenRen.RestSite;

internal static class RestSiteConfirmation
{
    public static async Task<bool> Show(LocString body, LocString title, LocString? cancel, LocString confirm,
        bool canConfirm = true, Action<NGenericPopup>? configure = null)
    {
        var modals = NModalContainer.Instance;
        if (modals is null || modals.OpenModal is not null || NGenericPopup.Create() is not { } popup)
            return false;
        modals.Add(popup);
        var confirmation = popup.WaitForConfirmation(body, title, cancel, confirm);
        if (configure is not null)
        {
            if (popup.IsNodeReady())
                configure(popup);
            else
                popup.Ready += () => configure(popup);
        }
        if (!canConfirm)
            popup.GetNode<NVerticalPopup>("VerticalPopup").YesButton.Disable();
        var accepted = await confirmation;
        if (GodotObject.IsInstanceValid(modals) && ReferenceEquals(modals.OpenModal, popup))
            modals.Clear();
        if (GodotObject.IsInstanceValid(popup) && popup.IsInsideTree())
            await popup.ToSignal(popup, Node.SignalName.TreeExited);
        return accepted;
    }
}
