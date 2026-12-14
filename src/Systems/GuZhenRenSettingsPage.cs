using System.Text.Json;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib;
using STS2RitsuLib.Data;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace GuZhenRen.Systems;

public sealed class GuZhenRenSettings
{
    public bool ReplaceGuWithQu { get; set; }
}

public static class GuZhenRenSettingsPage
{
    private const string DataKey = "settings";
    private const string SettingsFile = "settings.json";
    private static bool _registered;
    private static bool _replaceGuWithQu;
    private static bool _dirty;

    private static readonly ModSettingsCallbackValueBinding<bool>
        ReplaceGuWithQuBinding = new(
            Entry.ModId,
            DataKey,
            SaveScope.Global,
            ReadReplaceGuWithQu,
            WriteReplaceGuWithQu,
            Save);

    public static bool ReplaceGuWithQu => ReadReplaceGuWithQu();

    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        LoadSettings();

        RitsuLibFramework.RegisterModSettings(Entry.ModId, page => page
            .WithTitle(ModSettingsText.Dynamic(
                GetPageTitle,
                ReplaceGuWithQuBinding))
            .WithModDisplayName(ModSettingsText.Dynamic(
                GetPageTitle,
                ReplaceGuWithQuBinding))
            .WithVisibleOnHostSurfaces(
                ModSettingsHostSurface.MainMenu
                | ModSettingsHostSurface.RunPause)
            .AddSection("text", section => section
                .WithTitle(ModSettingsText.Dynamic(GetSectionTitle))
                .AddToggle(
                    "replace_gu_with_qu",
                    ModSettingsText.Dynamic(GetToggleLabel),
                    ReplaceGuWithQuBinding,
                    ModSettingsText.Dynamic(GetToggleDescription))));
    }

    private static void LoadSettings()
    {
        try
        {
            var storage = ModStorage.For(Entry.ModId);
            if (storage.Exists(SettingsFile))
            {
                var json = storage.ReadText(SettingsFile);
                if (json is null)
                {
                    Entry.Logger.Warn("Could not read settings. Leaving the existing file intact.");
                    return;
                }

                using var doc = JsonDocument.Parse(json);
                _replaceGuWithQu = doc.RootElement
                    .GetProperty(nameof(GuZhenRenSettings.ReplaceGuWithQu)).GetBoolean();
                return;
            }

            // Only import a legacy preference when there is no account-scoped file.
            var legacy = ModDataStore.For(Entry.ModId);
            legacy.Register<GuZhenRenSettings>(DataKey, SettingsFile, SaveScope.Global,
                autoCreateIfMissing: false);
            _replaceGuWithQu = legacy.Get<GuZhenRenSettings>(DataKey).ReplaceGuWithQu;
            _dirty = true;
            Save();
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"Could not load display settings: {ex.Message}");
        }
    }

    private static bool ReadReplaceGuWithQu() => _replaceGuWithQu;

    private static void WriteReplaceGuWithQu(bool value)
    {
        _replaceGuWithQu = value;
        _dirty = true;
        Save();
        RefreshLocalization();
    }

    private static void Save()
    {
        if (!_dirty)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(new GuZhenRenSettings
            {
                ReplaceGuWithQu = _replaceGuWithQu
            });
            if (ModStorage.For(Entry.ModId).WriteText(SettingsFile, json))
            {
                _dirty = false;
                return;
            }
            Entry.Logger.Warn("Settings write refused. Keeping this session's display preference.");
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"Could not save display settings: {ex.Message}");
        }
    }

    private static void RefreshLocalization()
    {
        var manager = LocManager.Instance;
        if (manager is not null)
        {
            manager.SetLanguage(manager.Language);
        }
    }

    private static bool IsChinese =>
        string.Equals(
            LocManager.Instance?.Language,
            "zhs",
            StringComparison.Ordinal);

    private static string GetPageTitle() => ReplaceGuWithQu
        ? "蛆真人"
        : "蛊真人";

    private static string GetSectionTitle() => IsChinese
        ? "文本显示"
        : "Text Display";

    private static string GetToggleLabel() => IsChinese
        ? "蛆模式"
        : "Maggot Mode";

    private static string GetToggleDescription() => IsChinese
        ? "将本模组中的相关文字替换为彩蛋版本。即时生效，仅影响显示。"
        : "Replaces this mod's related text with its easter-egg version. Applies immediately and only affects display text.";
}
