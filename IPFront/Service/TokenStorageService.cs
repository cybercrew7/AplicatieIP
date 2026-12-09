using System.Security.Claims;
using System.Text.Json;
using Microsoft.JSInterop;

namespace IPFront.Service
{
    public class TokenStorageService
    {
        private const string TokenStorageKey = "unilab_auth_token";
        private const string LegacyUserIdStorageKey = "unilab_current_user_id";

        private readonly IJSRuntime jsRuntime;

        public TokenStorageService(IJSRuntime _jsRuntime)
        {
            jsRuntime = _jsRuntime;
        }

        public async Task<string?> GetTokenAsync()
        {
            try
            {
                var token = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenStorageKey);
                return string.IsNullOrWhiteSpace(token) ? null : token;
            }
            catch
            {
                return null;
            }
        }

        public async Task SetTokenAsync(string token)
        {
            try
            {
                await jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenStorageKey, token);
                await jsRuntime.InvokeVoidAsync("localStorage.removeItem", LegacyUserIdStorageKey);
            }
            catch
            {
                // Ignore JS interop storage errors
            }
        }

        public async Task ClearTokenAsync()
        {
            try
            {
                await jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenStorageKey);
                await jsRuntime.InvokeVoidAsync("localStorage.removeItem", LegacyUserIdStorageKey);
            }
            catch
            {
                // Ignore JS interop storage errors
            }
        }

        public static ClaimsPrincipal? ParseClaimsPrincipalFromJwt(string? jwt, out int userId)
        {
            userId = 0;
            if (string.IsNullOrWhiteSpace(jwt))
            {
                return null;
            }

            var segments = jwt.Split('.');
            if (segments.Length != 3)
            {
                return null;
            }

            Dictionary<string, JsonElement>? payload;
            try
            {
                var jsonBytes = DecodeBase64Url(segments[1]);
                payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonBytes);
            }
            catch
            {
                return null;
            }

            if (payload is null)
            {
                return null;
            }

            if (!payload.TryGetValue("exp", out var expElement) || !TryGetInt64(expElement, out var expSeconds))
            {
                return null;
            }

            if (DateTimeOffset.FromUnixTimeSeconds(expSeconds) <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            var claims = new List<Claim>();
            foreach (var (key, value) in payload)
            {
                var claimType = MapClaimType(key);
                if (value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in value.EnumerateArray())
                    {
                        var text = item.ToString();
                        if (!string.IsNullOrEmpty(text))
                        {
                            claims.Add(new Claim(claimType, text));
                        }
                    }
                }
                else
                {
                    var text = value.ToString();
                    if (!string.IsNullOrEmpty(text))
                    {
                        claims.Add(new Claim(claimType, text));
                    }
                }
            }

            var idClaim = claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(idClaim, out userId) || userId <= 0)
            {
                return null;
            }

            var identity = new ClaimsIdentity(claims, "jwt");
            return new ClaimsPrincipal(identity);
        }

        private static string MapClaimType(string jwtKey) => jwtKey switch
        {
            "sub" or "nameid" => ClaimTypes.NameIdentifier,
            "email" => ClaimTypes.Email,
            "unique_name" or "name" => ClaimTypes.Name,
            "role" => ClaimTypes.Role,
            _ => jwtKey
        };

        private static bool TryGetInt64(JsonElement element, out long value)
        {
            if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out value))
            {
                return true;
            }
            if (element.ValueKind == JsonValueKind.String && long.TryParse(element.GetString(), out value))
            {
                return true;
            }
            value = 0;
            return false;
        }

        private static byte[] DecodeBase64Url(string base64Url)
        {
            var padded = base64Url.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }
            return Convert.FromBase64String(padded);
        }
    }
}
