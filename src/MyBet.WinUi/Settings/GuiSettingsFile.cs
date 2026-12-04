using System.IO;

namespace MyBet.WinUi.Settings
{
    public static class GuiSettingsFile
    {
        public static string PathFor(string dataDirectory) =>
            Path.Combine(dataDirectory, "gui-settings.json");
    }
}