using GuZhenRen.CardPools;
using GuZhenRen.Cards;
using GuZhenRen.Powers;
using GuZhenRen.Tags;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace GuZhenRen.LangYa.Cards;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaSelectiveTransformation()
    : AbstractShaZhaoCard(2, CardType.Power, CardRarity.Token, TargetType.Self, false)
{
    public override CardAssetProfile AssetProfile => new(PortraitPath: "res://GuZhenRen/images/cards/WanWuDaTongBian.png");
    public override IEnumerable<CardTag> Tags => [GuZhenRenTags.BianHuaDao];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay)
    {
        var owner = Owner.Creature;
        if (CombatState is not { } combat || owner.Powers.OfType<WanWuDaTongBianPowerBase>().Any())
            return;

        CardModel[] choices = [combat.CreateCard<LangYaKeepStrength>(Owner), combat.CreateCard<LangYaKeepDexterity>(Owner)];
        var prompt = new LocString("cards", Id.Entry + ".selectionScreenPrompt");
        var choice = (await CardSelectCmd.FromSimpleGrid(context, choices, Owner, new CardSelectorPrefs(prompt, 1))).FirstOrDefault();
        switch (choice)
        {
            case LangYaKeepStrength:
                await PowerCmd.Apply<LangYaKeepStrengthPower>(context, owner, 1, owner, this);
                break;
            case LangYaKeepDexterity:
                await PowerCmd.Apply<LangYaKeepDexterityPower>(context, owner, 1, owner, this);
                break;
        }
    }
}

public abstract class LangYaTransformationChoice()
    : GuZhenRenCardTemplate(-2, CardType.Skill, CardRarity.Token, TargetType.None, false)
{
    public override int Rank => 0;
    public override CardAssetProfile AssetProfile => new(PortraitPath: "res://GuZhenRen/images/cards/WanWuDaTongBian.png");
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay cardPlay) => Task.CompletedTask;
}

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaKeepStrength : LangYaTransformationChoice;

[RegisterCard(typeof(GuZhenRenCardPool))]
public sealed class LangYaKeepDexterity : LangYaTransformationChoice;

[RegisterPower]
public sealed class LangYaKeepStrengthPower : WanWuDaTongBianPowerBase
{
    protected override bool PreservesPower(PowerModel power) => power is StrengthPower;
}

[RegisterPower]
public sealed class LangYaKeepDexterityPower : WanWuDaTongBianPowerBase
{
    protected override bool PreservesPower(PowerModel power) => power is DexterityPower;
}
