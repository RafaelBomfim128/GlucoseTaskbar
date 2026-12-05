// Glucose Taskbar - Program for glucose monitoring
// Copyright (C) 2026 Rafael Assis

// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.

// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See the GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

using System.Security.Cryptography;
using System.Text;

namespace GlucoseTaskbar
{
    internal sealed class NightscoutClient
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

        private readonly Uri baseUri;
        private readonly string? apiSecretHash;

        private NightscoutClient(Uri baseUri, string? apiSecretHash)
        {
            this.baseUri = baseUri;
            this.apiSecretHash = apiSecretHash;
        }

        public static bool TryCreate(string? url, string? tokenOrSecret, out NightscoutClient? client)
        {
            client = null;
            if (!TryNormalizeBaseUri(url, out Uri? uri))
                return false;

            string? secret = tokenOrSecret?.Trim();
            client = new NightscoutClient(uri!, string.IsNullOrEmpty(secret) ? null : GetHashSha1(secret));
            return true;
        }

        public static bool TryNormalizeBaseUri(string? url, out Uri? uri)
        {
            uri = null;
            string value = url?.Trim() ?? string.Empty;
            if (value.Length == 0)
                return false;

            if (!value.Contains("://", StringComparison.Ordinal))
                value = $"https://{value}";
            if (!value.EndsWith('/'))
                value += "/";

            return Uri.TryCreate(value, UriKind.Absolute, out uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                && !string.IsNullOrEmpty(uri.Host);
        }

        // Nightscout accepts the SHA1 of either the API secret or an access token in the api-secret header
        public async Task<string> GetStringAsync(string relativeUrl, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUri, relativeUrl));
            if (apiSecretHash != null)
                request.Headers.Add("api-secret", apiSecretHash);

            using HttpResponseMessage response = await Http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        // Count is sized for 1-minute CGMs; Nightscout returns newest first
        public Task<string> GetEntriesSinceAsync(long fromMs, int maxCount, CancellationToken cancellationToken = default) =>
            GetStringAsync($"api/v1/entries.json?find[type]=sgv&find[date][$gte]={fromMs}&count={maxCount}", cancellationToken);

        public static string GetHashSha1(string input) =>
            Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(input)));
    }
}
