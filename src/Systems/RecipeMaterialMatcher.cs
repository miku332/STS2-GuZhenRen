namespace GuZhenRen.Systems;

internal static class RecipeMaterialMatcher
{
    // A card can fit multiple slots (including an upgraded Fang Wei Gu).
    // Augment existing assignments so a later slot can reuse a card only if the
    // earlier slot can move to a different instance.
    public static int[] Assign(int slotCount, int cardCount, Func<int, int, bool> matches)
    {
        var cardsBySlot = Enumerable.Repeat(-1, slotCount).ToArray();
        var slotsByCard = Enumerable.Repeat(-1, cardCount).ToArray();
        for (var slot = 0; slot < slotCount; slot++)
            TryAssign(slot, new bool[cardCount]);
        return cardsBySlot;

        bool TryAssign(int slot, bool[] visited)
        {
            for (var card = 0; card < cardCount; card++)
            {
                if (visited[card] || !matches(slot, card))
                    continue;
                visited[card] = true;
                var assignedSlot = slotsByCard[card];
                if (assignedSlot >= 0 && !TryAssign(assignedSlot, visited))
                    continue;
                slotsByCard[card] = slot;
                cardsBySlot[slot] = card;
                return true;
            }
            return false;
        }
    }
}
