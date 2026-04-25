using StardewModdingAPI;

namespace MultiSaveCheckpoint.Infrastructure;

internal static class DiagnosticContext
{
    public static string CurrentSaveFolder
    {
        get
        {
            string? saveFolderName = StardewModdingAPI.Constants.SaveFolderName;
            return string.IsNullOrWhiteSpace(saveFolderName)
                ? "<none>"
                : saveFolderName;
        }
    }
}
