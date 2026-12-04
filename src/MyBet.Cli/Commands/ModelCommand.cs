using Microsoft.Extensions.Options;
using MyBet.Infrastructure.Ollama;

namespace MyBet.Cli.Commands
{
    public static class ModelCommand
    {
        private const string DownloadUrl = "https://ollama.com/download";

        public static async Task<int> RunAsync( OllamaModelCatalog catalog, OllamaLifecycle lifecycle, IOptionsMonitor<OllamaOptions> options,
            string? name,  CancellationToken ct)
        {
            var current = options.CurrentValue.Model;

            var installed = await ListInstalledAsync(catalog, lifecycle, ct);
            if (installed is null) return 1;

            if (string.IsNullOrWhiteSpace(name))
            {
                PrintList(installed, current);
                return 0;
            }

            var wanted = name.Trim();
            var match = installed.FirstOrDefault(m => m.Matches(wanted));

            if (match is null)
            {
                Console.WriteLine($"Model '{wanted}' is not installed. Run: ollama pull {wanted}");
                return 1;
            }

            ModelSettingsFile.Save(CliSettingsFile.PathFor(UserDataDirectory.Resolve()), match.Name);
            Console.WriteLine($"Model set to {match.Name}.");

            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("Ollama__Model")))
                Console.WriteLine("Note: the Ollama__Model environment variable is set and overrides this setting.");

            return 0;
        }

        private static void PrintList(IReadOnlyList<OllamaModelInfo> installed, string current)
        {
            if (installed.Count == 0)
            {
                Console.WriteLine("Ollama is running, but no models are installed.");
                return;
            }

            Console.WriteLine($"Current model: {current}");
            foreach (var model in installed)
                Console.WriteLine($"{(model.Matches(current) ? "*" : " ")} {model.Display}");

            if (!installed.Any(m => m.Matches(current)))
                Console.WriteLine($"The current model '{current}' is not installed. Run: ollama pull {current}");
        }

        private static async Task<IReadOnlyList<OllamaModelInfo>?> ListInstalledAsync(
            OllamaModelCatalog catalog, OllamaLifecycle lifecycle, CancellationToken ct)
        {
            var found = await TryListAsync(catalog, ct);
            if (found is not null) return found;

            if (!lifecycle.IsInstalled)
            {
                Console.WriteLine($"Ollama isn't installed. Download it from {DownloadUrl}");
                return null;
            }

            Console.WriteLine("Starting Ollama...");
            try
            {
                await lifecycle.EnsureServerAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Console.WriteLine($"Couldn't start Ollama: {ex.Message}");
                return null;
            }

            found = await TryListAsync(catalog, ct);
            if (found is null)
                Console.WriteLine("Can't reach Ollama. Start it, then try again.");

            return found;
        }

        private static async Task<IReadOnlyList<OllamaModelInfo>?> TryListAsync(
            OllamaModelCatalog catalog, CancellationToken ct)
        {
            try
            {
                return await catalog.ListAsync(ct);
            }
            catch (Exception ex) when (ex is HttpRequestException ||
                                       (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                return null;
            }
        }
    }
}