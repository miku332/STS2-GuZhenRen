using GuZhenRen.Characters;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.RunData;

namespace GuZhenRen.LangYa;

public enum InheritanceRoute
{
    None,
    Sword,
    Strength,
    Declined,
    Wisdom,
    Blood,
    Fire,
    Exchange,
    Light,
    Transformation,
    OriginalRecipe
}

public enum TrialProgress
{
    None,
    Pending,
    Active,
    Failed,
    RewardPending,
    Claimed,
    Skipped
}

public sealed class InheritanceState
{
    public bool LangYaEncountered { get; set; }
    public int? ForcedEncounterFloor { get; set; }
    public string? ForcedEncounterLocation { get; set; }
    public int? OfferedAtFloor { get; set; }
    public InheritanceRoute Route { get; set; }
    public string? ChosenRecipeId { get; set; }
    public bool PurchasePending { get; set; }
    public bool RevisionSpent { get; set; }
    public string? RevisedCardId { get; set; }
    public int? RevisedCardAcquiredAt { get; set; }
    public TrialProgress Trial { get; set; }
    public int? TrialFloor { get; set; }
    public int ExchangeCount { get; set; }
    public int? LastExchangeFloor { get; set; }
    public string? CompletedRestSiteLocation { get; set; }
}

internal static class InheritanceProgress
{
    private static PlayerRunSavedData<InheritanceState> _data = null!;

    public static void Initialize() =>
        _data = RunSavedDataStore.For(Entry.ModId)
            .RegisterPerPlayer<InheritanceState>("lang-ya-inheritance",
                options: new RunSavedDataOptions { WritePolicy = RunSavedDataWritePolicy.WhenNonDefault });

    public static InheritanceState Get(Player player) => _data.Get(player);

    public static bool IsStoryWindow(Player player) =>
        player.Character is FangYuanCharacter
        && RunManager.Instance.NetService?.Type == NetGameType.Singleplayer
        && player.RunState.CurrentActIndex is 1 or 2
        && !player.Relics.Any(relic =>
            relic.GetType().Assembly.GetName().Name == "EndlessMode"
            && relic.GetType().Name is "PlagueSpear" or "PlagueShield");
}
