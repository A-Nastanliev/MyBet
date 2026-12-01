using System.Net.Http.Json;
using MyBet.Infrastructure.Ollama.Dtos;

namespace MyBet.Infrastructure.Ollama
{
    public sealed class OllamaModelCatalog
    {
        private readonly HttpClient _http;

        public OllamaModelCatalog(HttpClient http) => _http = http;

        public async Task<IReadOnlyList<OllamaModelInfo>> ListAsync(CancellationToken ct = default)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(3));

            var tags = await _http.GetFromJsonAsync<OllamaTagsResponse>("/api/tags", cts.Token);

            return tags?.Models?.OrderBy(m => m.Name).ToList() ?? [];
        }
    }
}