using System.Net.Http.Headers;

namespace IPFront.Service
{
    public class AuthMessageHandler : DelegatingHandler
    {
        private readonly TokenStorageService tokenStorage;

        public AuthMessageHandler(TokenStorageService _tokenStorage)
        {
            tokenStorage = _tokenStorage;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = await tokenStorage.GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
