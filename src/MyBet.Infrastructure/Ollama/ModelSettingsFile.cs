using System.Text.Json;
using System.Text.Json.Nodes;

namespace MyBet.Infrastructure.Ollama
{
    public static class ModelSettingsFile
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public static void Save(string path, string model)
        {
            path = Path.GetFullPath(path);
            var root = Load(path);

            if (root["Ollama"] is not JsonObject ollama)
            {
                ollama = new JsonObject();
                root["Ollama"] = ollama;
            }

            ollama["Model"] = model;

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            File.WriteAllText(temp, root.ToJsonString(JsonOptions));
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