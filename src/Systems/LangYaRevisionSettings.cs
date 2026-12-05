using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Data;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace GuZhenRen.Systems;

internal static class LangYaRevisionSettings
{
    public const string Key = "lang_ya_revisions";
    private static string? _modId;

    internal sealed class Preferences
    {
        public bool Enabled { get; set; }
    }

    public static bool Enabled => _modId is not null && ModDataStore.For(_modId).Get<Preferences>(Key).Enabled;

    public static ModSettingsCallbackValueBinding<bool> Register(string modId, Action refresh)
    {
        _modId = modId;
        ModDataStore.For(modId).Register<Preferences>(Key, "lang-ya-revisions.json", SaveScope.Global,
            defaultFactory: static () => new Preferences(), autoCreateIfMissing: true);
        return new ModSettingsCallbackValueBinding<bool>(modId, Key, SaveScope.Global,
            () => Enabled,
            value =>
            {
                ModDataStore.For(modId).Modify<Preferences>(Key, preferences => preferences.Enabled = value);
                refresh();
            },
            () => ModDataStore.For(modId).Save(Key));
    }

    public static void AddSection(ModSettingsPageBuilder page, ModSettingsCallbackValueBinding<bool> binding) =>
        page.AddSection("lang_ya", section => section
            .WithTitle(ModSettingsText.Dynamic(SectionTitle))
            .AddToggle(Key, ModSettingsText.Dynamic(Label), binding, ModSettingsText.Dynamic(Description)));

    public static string SectionTitle() => IsChinese ? "琅琊传承" : "Lang Ya Inheritance";
    public static string Label() => IsChinese ? "启用琅琊改方" : "Enable Lang Ya Revisions";
    public static string Description() => IsChinese
        ? "开启改方、重炼和炼道试炼。关闭时仍可领取原方、合炼和换蛊。已炼成的改方可继续使用。"
        : "Enables revisions, reforging, and the refinement trial. Original recipes, crafting, and Gu exchange remain available. Already refined cards stay playable.";

    private static bool IsChinese => LocManager.Instance?.Language == "zhs";
}
