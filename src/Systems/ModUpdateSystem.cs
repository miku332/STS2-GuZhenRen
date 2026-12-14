using System.Reflection;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Ui.Toast;
using STS2RitsuLib.Updates;

namespace GuZhenRen.Systems;

internal static class ModUpdateSystem
{
    private const ulong WorkshopItemId = 3781723792;
    private const string Downloads = "https://github.com/miku332/STS2-GuZhenRen/releases";
    private const string Workshop = "https://steamcommunity.com/sharedfiles/filedetails/?id=3781723792";
    private const string Manifest = "https://raw.githubusercontent.com/miku332/STS2-GuZhenRen/beta/updates/0.115.0.json";
    private static IDisposable? _steamCheck;

    public static IDisposable Register(Assembly assembly) =>
        RitsuLibFramework.SubscribeLifecycleOnce<MainMenuReadyEvent>(
            evt => { _ = CheckAsync(assembly); }, replayCurrentState: true);

    private static async Task CheckAsync(Assembly assembly)
    {
        try
        {
            var mod = ModHelper.GetLoadedMods().FirstOrDefault(info => info.Id == Entry.ModId);
            var workshop = mod?.Source == ModSource.SteamWorkshop;
            var options = new ModUpdateCheckOptions
            {
                ModId = Entry.ModId,
                DisplayName = "Gu Zhen Ren / 蛊真人 (0.115.0)",
                CurrentVersion = Entry.Version,
                ManifestUri = new Uri(Manifest),
                ReleasePageUri = new Uri(workshop ? Workshop : Downloads),
                ToastDurationSeconds = 10.0,
                SkipWhenLoadedFromSteamWorkshop = true,
                InstallSourceAssembly = assembly,
                SteamWorkshopItemId = WorkshopItemId,
            };

            if (workshop)
            {
                // Retain the framework's Steam-managed subscription update flow.
                _steamCheck ??= RitsuLibFramework.RegisterModUpdateCheck(options);
                return;
            }

            var result = await RitsuLibFramework.CheckForModUpdateAsync(options);
            if (result.Status == ModUpdateCheckStatus.UpdateAvailable)
            {
                // Never follow a URL supplied by downloaded data.
                RitsuToastService.Show(new RitsuToastRequest(
                    result.Message ?? "A new version of Gu Zhen Ren is available.",
                    result.Title ?? options.DisplayName, null, RitsuToastLevel.Info, 10.0,
                    () => ModHelper.OpenLink(Downloads)) { IsPersistent = false });
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"Unable to check for updates: {ex.Message}");
        }
    }
}
