using System.Text.Json.Nodes;
using MyBet.Infrastructure.Ollama;
using MyBet.Tests.Support;

namespace MyBet.Tests.Infrastructure
{
    public class ModelSettingsFileTests
    {
        [Fact]
        public void Creates_the_file_and_the_directory()
        {
            using var dir = new TempDirectory();
            var path = Path.Combine(dir.FullPath, "nested", "cli-settings.json");

            ModelSettingsFile.Save(path, "qwen2.5vl:3b");

            Assert.Equal("qwen2.5vl:3b", ReadModel(path));
        }

        [Fact]
        public void Keeps_other_settings()
        {
            using var dir = new TempDirectory();
            var path = dir.AddFile("cli-settings.json",
                """{ "Ollama": { "Model": "old", "NumCtx": 8192 }, "Other": 1 }"""u8.ToArray());

            ModelSettingsFile.Save(path, "new");

            var root = JsonNode.Parse(File.ReadAllText(path))!;
            Assert.Equal("new", root["Ollama"]!["Model"]!.GetValue<string>());
            Assert.Equal(8192, root["Ollama"]!["NumCtx"]!.GetValue<int>());
            Assert.Equal(1, root["Other"]!.GetValue<int>());
        }

        [Fact]
        public void Corrupt_file_is_replaced()
        {
            using var dir = new TempDirectory();
            var path = dir.AddFile("cli-settings.json", "{ not json"u8.ToArray());

            ModelSettingsFile.Save(path, "qwen2.5vl:3b");

            Assert.Equal("qwen2.5vl:3b", ReadModel(path));
        }

        private static string ReadModel(string path) =>
            JsonNode.Parse(File.ReadAllText(path))!["Ollama"]!["Model"]!.GetValue<string>();
    }
}