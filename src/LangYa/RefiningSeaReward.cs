using GuZhenRen.Cards;
using GuZhenRen.Systems;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib.Combat.Rewards;

namespace GuZhenRen.LangYa;

internal sealed class RefiningSeaReward(Player player) : ModCustomReward(player)
{
    private const int Gold = 45;
    private static RewardType _type;
    private bool _selecting;

    public static void Register() =>
        _type = ModRewardRegistry.Register("LANG_YA_REFINING_SEA", (_, owner, _) => new RefiningSeaReward(owner)).RewardType;

    public override RewardType ModRewardType => _type;
    protected override string DescriptionLocKey => "LANG_YA_REFINING_SEA.name";
    protected override string RewardIconPath => ImageHelper.GetImagePath("ui/reward_screen/reward_icon_money.png");

    private static LocString Text(string key) => new("gameplay_ui", "LANG_YA_REFINING_SEA." + key);

    private static bool CanUpgrade(CardModel card) => card.IsUpgradable && card is not AbstractBenMingGuCard;

    internal static void RemoveFromOpenScreen()
    {
        var screen = NOverlayStack.Instance?.GetChildren().OfType<NRewardsScreen>().LastOrDefault();
        if (screen?.GetNodeOrNull<Control>("%RewardsContainer") is not { } container)
            return;
        foreach (var button in container.GetChildren().OfType<NRewardButton>())
        {
            if (button.IsQueuedForDeletion() || button.Reward is not RefiningSeaReward reward)
                continue;
            reward.OnSkipped();
            screen.RewardCollectedFrom(button);
        }
    }

    protected override async Task<bool> OnSelect()
    {
        var state = InheritanceProgress.Get(Player);
        if (!LangYaRevisionSettings.Enabled || _selecting || state.Trial != TrialProgress.RewardPending
            || Player.RunState.CurrentRoom is not CombatRoom room)
            return false;
        _selecting = true;
        try
        {
            var canUpgrade = Player.Deck.Cards.Any(CanUpgrade);
            var popup = NGenericPopup.Create();
            if (popup is null || NModalContainer.Instance is null)
                return false;
            NModalContainer.Instance.Add(popup);
            var chooseUpgrade = await popup.WaitForConfirmation(Text("description"), Text("name"),
                Text(canUpgrade ? "gold" : "back"), Text(canUpgrade ? "upgrade" : "gold"));
            if (!LangYaRevisionSettings.Enabled || state.Trial != TrialProgress.RewardPending)
                return false;
            if (chooseUpgrade && canUpgrade)
            {
                var chosen = (await CardSelectCmd.FromDeckGeneric(Player,
                    new CardSelectorPrefs(Text("pick"), 1) { Cancelable = true, RequireManualConfirmation = true },
                    CanUpgrade)).FirstOrDefault();
                if (!LangYaRevisionSettings.Enabled || chosen is null || !Player.Deck.Cards.Contains(chosen) || !CanUpgrade(chosen))
                    return false;
                CardCmd.Upgrade(chosen);
            }
            else if (!canUpgrade && !chooseUpgrade)
            {
                return false;
            }
            else
            {
                await PlayerCmd.GainGold(Gold, Player);
            }
            state.Trial = TrialProgress.Claimed;
            await SaveManager.Instance.SaveRun(room, saveProgress: false);
            return true;
        }
        finally
        {
            _selecting = false;
        }
    }

    public override void OnSkipped()
    {
        var state = InheritanceProgress.Get(Player);
        if (state.Trial == TrialProgress.RewardPending)
            state.Trial = TrialProgress.Skipped;
    }

    public override void MarkContentAsSeen() { }
}
