using System.Reflection;
using STS2RitsuLib;
using STS2RitsuLib.Updates;

namespace GuZhenRen.Systems;

internal static class ModUpdateSystem
{
    private const ulong WorkshopItemId = 3781723792;

    private static readonly Uri ManifestUri = new(
        "https://raw.githubusercontent.com/miku332/STS2-GuZhenRen/main/updates/0.111.1.json");

    private static readonly Uri WorkshopPageUri = new(
        "https://steamcommunity.com/sharedfiles/filedetails/?id=3781723792");

    private static readonly Uri ManualDownloadUri = new(
        "https://github.com/miku332/STS2-GuZhenRen/releases/latest");

    public static IDisposable? Register(Assembly assembly)
    {
        try
        {
            var releasePageUri = RitsuLibFramework.IsAssemblyLoadedFromSteamWorkshopItem(
                assembly,
                WorkshopItemId)
                ? WorkshopPageUri
                : ManualDownloadUri;

            var registration = RitsuLibFramework.RegisterModUpdateCheck(new ModUpdateCheckOptions
            {
                ModId = Entry.ModId,
                DisplayName = "Gu Zhen Ren / 蛊真人 (0.111.1)",
                CurrentVersion = Entry.Version,
                ManifestUri = ManifestUri,
                ReleasePageUri = releasePageUri,
                ToastDurationSeconds = 10.0,
                InstallSourceAssembly = assembly,
                SteamWorkshopItemId = WorkshopItemId,
            });

            Entry.Logger.Info(
                $"Registered update check for version {Entry.Version} using {ManifestUri}.");
            return registration;
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"Unable to register the update check: {ex.Message}");
            return null;
        }
    }
}
