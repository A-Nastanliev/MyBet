using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MyBet.Infrastructure.Ollama
{
    public sealed class OllamaLifecycle : IAsyncDisposable
    {
        private readonly HttpClient _http;
        private readonly IOptionsMonitor<OllamaOptions> _options;
        private readonly ILogger<OllamaLifecycle> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);

        private Process? _process;
        private bool _serverReady;
        private string? _loadedModel;
        private bool _disposed;

        public OllamaLifecycle(HttpClient http, IOptionsMonitor<OllamaOptions> options, ILogger<OllamaLifecycle> logger)
        {
            _http = http;
            _options = options;
            _logger = logger;
        }

        private OllamaOptions Options => _options.CurrentValue;

        public bool IsInstalled => ResolveExecutable() is not null;

        public async Task EnsureServerAsync(CancellationToken ct = default)
        {
            if (!Options.ManageLifecycle) return;

            await _gate.WaitAsync(ct);
            try
            {
                await StartServerAsync(ct);
            }
            finally
            {
                _gate.Release();
            }
        }

        public async Task EnsureStartedAsync(CancellationToken ct = default)
        {
            var options = Options;
            if (!options.ManageLifecycle) return;
            if (_serverReady && _loadedModel == options.Model) return;

            await _gate.WaitAsync(ct);
            try
            {
                await StartServerAsync(ct);
                _serverReady = true;

                if (_loadedModel != options.Model)
                    await SwitchModelAsync(options, ct);
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task StartServerAsync(CancellationToken ct)
        {
            if (_process is { HasExited: false } || await IsServerUpAsync(ct))
            {
                _logger.LogInformation("Ollama is already running.");
                return;
            }

            _logger.LogInformation("Starting Ollama...");
            StartServerProcess();
            await WaitForServerAsync(ct);
        }

        private async Task SwitchModelAsync(OllamaOptions options, CancellationToken ct)
        {
            await EnsureModelInstalledAsync(options.Model, ct);

            if (_loadedModel is not null)
            {
                _logger.LogInformation("Unloading model {Model}...", _loadedModel);
                await UnloadModelAsync(_loadedModel, ct);
                _loadedModel = null;
            }

            _logger.LogInformation("Loading model {Model}...", options.Model);
            await LoadModelAsync(options, ct);
            _loadedModel = options.Model;
            _logger.LogInformation("Ollama ready.");
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed) return;
            _disposed = true;

            if (!Options.ManageLifecycle) return;

            try
            {
                if (_process is { HasExited: false })
                {
                    _logger.LogInformation("Stopping Ollama...");
                    _process.Kill(entireProcessTree: true);
                    using var exitCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await _process.WaitForExitAsync(exitCts.Token);
                }
                else if (_loadedModel is not null)
                {
                    _logger.LogInformation("Unloading model...");
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await UnloadModelAsync(_loadedModel, cts.Token);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ollama cleanup failed.");
            }
            finally
            {
                _process?.Dispose();
                _process = null;
                _gate.Dispose();
            }
        }

        private async Task<bool> IsServerUpAsync(CancellationToken ct)
        {
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(2));
                using var response = await _http.GetAsync("/api/tags", cts.Token);
                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException) { return false; }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return false; }
        }

        private void StartServerProcess()
        {
            var exe = ResolveExecutable()
                ?? throw new FileNotFoundException(
                    "Could not find the Ollama executable. Install Ollama or set Ollama:ExecutablePath in appsettings.json.");

            var psi = new ProcessStartInfo(exe, "serve")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            var uri = new Uri(Options.BaseUrl);
            psi.Environment["OLLAMA_HOST"] = $"{uri.Host}:{uri.Port}";

            _process = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start the Ollama process.");

            _process.OutputDataReceived += (_, _) => { };
            _process.ErrorDataReceived += (_, _) => { };
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
        }

        private string? ResolveExecutable()
        {
            var configured = Options.ExecutablePath;
            if (!string.IsNullOrWhiteSpace(configured))
                return File.Exists(configured) ? configured : null;

            var names = OperatingSystem.IsWindows() ? new[] { "ollama.exe" } : new[] { "ollama" };
            var pathDirs = (Environment.GetEnvironmentVariable("PATH") ?? "")
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

            foreach (var dir in pathDirs)
                foreach (var name in names)
                {
                    var candidate = Path.Combine(dir.Trim('"'), name);
                    if (File.Exists(candidate)) return candidate;
                }

            if (OperatingSystem.IsWindows())
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var installed = Path.Combine(local, "Programs", "Ollama", "ollama.exe");
                if (File.Exists(installed)) return installed;
            }

            return null;
        }

        private async Task WaitForServerAsync(CancellationToken ct)
        {
            var timeout = Options.StartupTimeoutSeconds;
            var deadline = DateTime.UtcNow.AddSeconds(timeout);

            while (DateTime.UtcNow < deadline)
            {
                if (_process is { HasExited: true })
                    throw new InvalidOperationException($"Ollama exited during startup (exit code {_process.ExitCode}).");

                if (await IsServerUpAsync(ct)) return;
                await Task.Delay(500, ct);
            }

            throw new TimeoutException($"Ollama did not respond within {timeout} seconds.");
        }

        private async Task EnsureModelInstalledAsync(string wanted, CancellationToken ct)
        {
            using var response = await _http.GetAsync("/api/tags", ct);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var wantedLatest = wanted.Contains(':') ? wanted : wanted + ":latest";

            var installed = doc.RootElement.TryGetProperty("models", out var models)
                && models.EnumerateArray().Any(m =>
                {
                    var name = m.GetProperty("name").GetString();
                    return name == wanted || name == wantedLatest;
                });

            if (!installed)
                throw new InvalidOperationException(
                    $"Model '{wanted}' is not installed. Run: ollama pull {wanted}");
        }

        private async Task LoadModelAsync(OllamaOptions options, CancellationToken ct)
        {
            using var response = await _http.PostAsJsonAsync("/api/generate", new
            {
                model = options.Model,
                keep_alive = options.KeepAlive,
                options = new { num_ctx = options.NumCtx }
            }, ct);

            response.EnsureSuccessStatusCode();
        }

        private async Task UnloadModelAsync(string model, CancellationToken ct)
        {
            using var response = await _http.PostAsJsonAsync("/api/generate",
                new { model, keep_alive = 0 }, ct);
        }
    }
}