namespace MyBet.Cli
{
    public static class CliSettingsFile
    {
        public static string PathFor(string dataDirectory) =>
            Path.Combine(dataDirectory, "cli-settings.json");
    }
}