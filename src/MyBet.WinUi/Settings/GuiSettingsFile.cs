using System.Text.Json;
using System.Text.Json.Nodes;
using System.IO;

namespace MyBet.WinUi.Settings
{

    public static class GuiSettingsFile
    {
        public static string PathFor(string dataDirectory) =>
            Path.Combine(dataDirectory, "gui-settings.json");

        public static void SaveModel(string dataDirectory, string model)
        {
            var path = PathFor(dataDirectory);
            var root = Load(path);

            if (root["Ollama"] is not JsonObject ollama)
            {
                ollama = new JsonObject();
                root["Ollama"] = ollama;
            }

            ollama["Model"] = model;
            var json = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            var temp = path + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, path, overwrite: true);
        }

        private static JsonObject Load(string path)
        {
            try
            {
                return File.Exists(path)
                    ? JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject()
                    : new JsonObject();
            }
            catch (JsonException)
            {
                return new JsonObject();
            }
        }
    }
}