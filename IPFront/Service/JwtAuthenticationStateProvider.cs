using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace IPFront.Service
{
    public class JwtAuthenticationStateProvider : AuthenticationStateProvider
    {
        private static readonly AuthenticationState AnonymousState = new(new ClaimsPrincipal(new ClaimsIdentity()));
        private readonly TokenStorageService tokenStorage;

        public JwtAuthenticationStateProvider(TokenStorageService _tokenStorage)
        {
            tokenStorage = _tokenStorage;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var token = await tokenStorage.GetTokenAsync();
            var principal = TokenStorageService.ParseClaimsPrincipalFromJwt(token, out _);

            if (principal is null)
            {
                if (!string.IsNullOrEmpty(token))
                {
                    await tokenStorage.ClearTokenAsync();
                }
                return AnonymousState;
            }

            return new AuthenticationState(principal);
        }

        public void NotifyUserAuthentication(string token)
        {
            var principal = TokenStorageService.ParseClaimsPrincipalFromJwt(token, out _);
            var authState = principal is not null
                ? new AuthenticationState(principal)
                : AnonymousState;

            NotifyAuthenticationStateChanged(Task.FromResult(authState));
        }

        public void NotifyUserLogout()
        {
            NotifyAuthenticationStateChanged(Task.FromResult(AnonymousState));
        }
    }
}
