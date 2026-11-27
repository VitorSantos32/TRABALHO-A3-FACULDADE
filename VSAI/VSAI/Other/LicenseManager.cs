using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Other
{

    internal static class LicenseManager
    {
        private const string SupabaseUrl = "https://mdzbkdyuyimopovqsuaa.supabase.co";

        private const string AnonKey =
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im1kemJrZHl1eWltb3BvdnFzdWFhIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTU0Njk3NzYsImV4cCI6MjExMTA0NTc3Nn0.tkxUjaFR7yy1P1gn2p4uwKr-UUccYMjBqAVApl6dwDc";

        private static readonly string KeyFilePath = Path.Combine("bin", "license.key");

        private static readonly TimeSpan OfflineGrace = TimeSpan.FromHours(24);

        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.TryAddWithoutValidation("apikey", AnonKey);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AnonKey);
            return client;
        }

        public sealed record VerifyResult(bool Success, string Message, int DaysLeft, bool NetworkError = false);

        public sealed record CachedLicense(string Key, DateTime LastValidatedUtc, int DaysLeft);

        #region Local cache (encrypted)

        public static string? LoadSavedKey() => LoadCached()?.Key;

        public static CachedLicense? LoadCached()
        {
            try
            {
                if (!File.Exists(KeyFilePath))
                    return null;

                string raw = File.ReadAllText(KeyFilePath).Trim();
                if (string.IsNullOrEmpty(raw))
                    return null;

                string? json = DataProtection.Unprotect(raw);
                if (json != null)
                {
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    string key = root.TryGetProperty("key", out var k) ? k.GetString() ?? string.Empty : string.Empty;
                    long ts = root.TryGetProperty("ts", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt64() : 0;
                    int days = root.TryGetProperty("days", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetInt32() : 0;
                    string cachedHwid = root.TryGetProperty("hwid", out var h) ? h.GetString() ?? string.Empty : string.Empty;

                    if (!string.IsNullOrEmpty(cachedHwid) &&
                        !string.Equals(cachedHwid, HardwareId.Get(), StringComparison.OrdinalIgnoreCase))
                        return null;

                    if (!string.IsNullOrEmpty(key))
                        return new CachedLicense(key, DateTimeOffset.FromUnixTimeSeconds(ts).UtcDateTime, days);
                    return null;
                }

                return new CachedLicense(raw, DateTime.MinValue, 0);
            }
            catch
            {
                return null;
            }
        }

        public static void SaveValidated(string key, int daysLeft)
        {
            try
            {
                string? dir = Path.GetDirectoryName(KeyFilePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var payload = JsonSerializer.Serialize(new Dictionary<string, object?>
                {
                    ["key"] = key.Trim(),
                    ["ts"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ["days"] = daysLeft,
                    ["hwid"] = HardwareId.Get()
                });

                string? protectedBlob = DataProtection.Protect(payload);
                File.WriteAllText(KeyFilePath, protectedBlob ?? key.Trim());
            }
            catch
            {
            }
        }

        public static void ClearSavedKey()
        {
            try
            {
                if (File.Exists(KeyFilePath))
                    File.Delete(KeyFilePath);
            }
            catch
            {
            }
        }

        public static VerifyResult? TryOfflineGrace(string key)
        {
            CachedLicense? cached = LoadCached();
            if (cached == null || cached.LastValidatedUtc == DateTime.MinValue)
                return null;

            if (!string.Equals(cached.Key.Trim(), key.Trim(), StringComparison.OrdinalIgnoreCase))
                return null;

            TimeSpan age = DateTime.UtcNow - cached.LastValidatedUtc;
            if (age < TimeSpan.Zero || age > OfflineGrace)
                return null;

            int hoursLeft = (int)Math.Ceiling((OfflineGrace - age).TotalHours);
            return new VerifyResult(true, $"Acesso liberado (offline, reconecte em até {hoursLeft}h)", cached.DaysLeft);
        }

        #endregion

        public static async Task<VerifyResult> VerifyAsync(string licenseKey)
        {
            string key = (licenseKey ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(key))
                return new VerifyResult(false, "Digite uma chave.", 0);

            string hwid = HardwareId.Get();

            string payload = JsonSerializer.Serialize(new Dictionary<string, object?> { ["p_key"] = key, ["p_hwid"] = hwid });

            const int maxAttempts = 2;
            VerifyResult lastNetworkError = new(false, "Falha de conexão.", 0, NetworkError: true);

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseUrl}/rest/v1/rpc/verify_license")
                    {
                        Content = new StringContent(payload, Encoding.UTF8, "application/json")
                    };

                    using var response = await Http.SendAsync(request);
                    string body = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {

                        bool transient = (int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests;
                        if (transient && attempt < maxAttempts)
                        {
                            await Task.Delay(600);
                            continue;
                        }
                        return new VerifyResult(false, $"Erro do servidor ({(int)response.StatusCode}). Tente novamente.", 0);
                    }

                    using var doc = JsonDocument.Parse(body);
                    JsonElement row = doc.RootElement;
                    if (row.ValueKind == JsonValueKind.Array)
                    {
                        if (row.GetArrayLength() == 0)
                            return new VerifyResult(false, "Resposta vazia do servidor.", 0);
                        row = row[0];
                    }

                    string status = row.TryGetProperty("status", out var s) ? s.GetString() ?? string.Empty : string.Empty;
                    string message = row.TryGetProperty("message", out var m) ? m.GetString() ?? string.Empty : string.Empty;
                    int daysLeft = row.TryGetProperty("days_left", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetInt32() : 0;

                    bool ok = string.Equals(status, "success", StringComparison.OrdinalIgnoreCase);
                    return new VerifyResult(ok, string.IsNullOrEmpty(message) ? (ok ? "Acesso liberado" : "Falha na validação.") : message, daysLeft);
                }
                catch (TaskCanceledException)
                {
                    lastNetworkError = new VerifyResult(false, "Tempo esgotado ao conectar. Verifique sua internet.", 0, NetworkError: true);
                }
                catch (HttpRequestException ex)
                {
                    lastNetworkError = new VerifyResult(false, $"Sem conexão: {ex.Message}", 0, NetworkError: true);
                }
                catch (Exception ex)
                {
                    return new VerifyResult(false, $"Falha de conexão: {ex.Message}", 0, NetworkError: true);
                }

                if (attempt < maxAttempts)
                    await Task.Delay(600);
            }

            return lastNetworkError;
        }
    }
}
