using System.Runtime.CompilerServices;
using Godot;
using GuZhenRen.RestSite;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace GuZhenRen.Patches;

[HarmonyPatch(typeof(NRestSiteRoom), nameof(NRestSiteRoom.MethodName.UpdateRestSiteOptions))]
internal static class RestSiteOptionLayoutPatch
{
    private static readonly ConditionalWeakTable<NRestSiteRoom, Layout> Layouts = new();
    private static readonly AccessTools.FieldRef<NRestSiteRoom, float> DescriptionRestY =
        AccessTools.FieldRefAccess<NRestSiteRoom, float>("_originalDescriptionYPos");

    private static void Postfix(NRestSiteRoom __instance)
    {
        if (__instance.GetNodeOrNull<HBoxContainer>("%ChoicesContainer") is not { } container)
            return;

        // The room uses direct children for option lookup, effects and focus.
        // Keep those nodes and lay them out after the HBox computes their sizes.
        Layouts.GetValue(__instance, room => new Layout(room, container));
        container.QueueSort();
    }

    private sealed class Layout
    {
        private readonly NRestSiteRoom _room;
        private readonly HBoxContainer _container;
        private readonly Control _description;
        private readonly float _descriptionY;

        public Layout(NRestSiteRoom room, HBoxContainer container)
        {
            _room = room;
            _container = container;
            _description = room.GetNode<Control>("%Description");
            _descriptionY = DescriptionRestY(room);
            var viewport = room.GetViewport();
            container.SortChildren += Arrange;
            viewport.SizeChanged += container.QueueSort;
            container.TreeExiting += () => viewport.SizeChanged -= container.QueueSort;
        }

        private void Arrange()
        {
            var buttons = _container.GetChildren().OfType<NRestSiteButton>()
                .Where(button => !button.IsQueuedForDeletion()).ToArray();
            if (buttons.Length == 0)
            {
                MoveDescription(_descriptionY);
                return;
            }

            const float sideMargin = 48;
            const float columnGap = 42;
            const float rowGap = 20;
            var viewport = _room.GetViewportRect();
            var top = _container.GlobalPosition.Y;
            var cell = new Vector2(buttons.Max(b => b.GetCombinedMinimumSize().X),
                buttons.Max(b => b.GetCombinedMinimumSize().Y));
            var width = Mathf.Max(1, viewport.Size.X - 2 * sideMargin);
            var columns = Math.Max(1, (int)((width + columnGap) / (cell.X + columnGap)));
            var rows = buttons.GroupBy(button => button.Option is AssembleShaZhaoRestSiteOption or IFreeRestSiteOption)
                .OrderBy(group => group.Key).SelectMany(group => group.Chunk(columns)).ToArray();

            var height = Mathf.Max(1, viewport.Position.Y + viewport.Size.Y * 0.59f - top);
            var scale = Mathf.Min(1, Mathf.Min(width / cell.X, height / (rows.Length * cell.Y + (rows.Length - 1) * rowGap)));
            var stride = (cell.Y + rowGap) * scale;
            for (var y = 0; y < rows.Length; y++)
            {
                var row = rows[y];
                var rowWidth = (row.Length * cell.X + (row.Length - 1) * columnGap) * scale;
                var left = viewport.GetCenter().X - rowWidth / 2;
                for (var x = 0; x < row.Length; x++)
                {
                    var button = row[x];
                    button.Scale = Vector2.One * scale;
                    button.GlobalPosition = new Vector2(left + x * (cell.X + columnGap) * scale, top + y * stride);
                    button.FocusNeighborLeft = row[(x + row.Length - 1) % row.Length].GetPath();
                    button.FocusNeighborRight = row[(x + 1) % row.Length].GetPath();
                }
            }

            for (var y = 0; y < rows.Length; y++)
            {
                foreach (var button in rows[y])
                {
                    button.FocusNeighborTop = Nearest(rows[Math.Max(0, y - 1)], button).GetPath();
                    button.FocusNeighborBottom = Nearest(rows[Math.Min(rows.Length - 1, y + 1)], button).GetPath();
                }
            }

            var bottom = top + (rows.Length - 1) * stride + cell.Y * scale;
            var descriptionOrigin = ((Control)_description.GetParent()).GlobalPosition.Y;
            MoveDescription(Mathf.Max(_descriptionY, bottom + 30 - descriptionOrigin));
        }

        private static NRestSiteButton Nearest(NRestSiteButton[] row, NRestSiteButton button) =>
            row.MinBy(candidate => Mathf.Abs(candidate.GetGlobalRect().GetCenter().X - button.GetGlobalRect().GetCenter().X))!;

        private void MoveDescription(float y)
        {
            // Preserve the room's existing description animation offset.
            var offset = y - DescriptionRestY(_room);
            DescriptionRestY(_room) = y;
            _description.Position += new Vector2(0, offset);
        }
    }
}
