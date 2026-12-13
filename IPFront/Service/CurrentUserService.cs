using System.Net;
using Shared.DTO;

namespace IPFront.Service
{
    public class CurrentUserService
    {
        private readonly UserApiClient userApi;
        private readonly TokenStorageService tokenStorage;
        private readonly JwtAuthenticationStateProvider authStateProvider;
        private UserMinDTO? currentUser;
        private Task<UserMinDTO?>? loadTask;

        public CurrentUserService(
            UserApiClient _userApi,
            TokenStorageService _tokenStorage,
            JwtAuthenticationStateProvider _authStateProvider)
        {
            userApi = _userApi;
            tokenStorage = _tokenStorage;
            authStateProvider = _authStateProvider;
        }

        public event Action? OnChange;

        public int UserId { get; private set; } = 0;

        public UserMinDTO? CurrentUser => currentUser;

        public async Task<UserMinDTO?> GetCurrentUserAsync()
        {
            var token = await tokenStorage.GetTokenAsync();
            var principal = TokenStorageService.ParseClaimsPrincipalFromJwt(token, out var parsedId);

            if (principal is null || parsedId <= 0)
            {
                if (!string.IsNullOrEmpty(token) || UserId != 0 || currentUser is not null)
                {
                    await LogoutAsync();
                }
                return null;
            }

            UserId = parsedId;

            if (currentUser is not null && currentUser.Id == UserId)
            {
                return currentUser;
            }

            if (loadTask is null || loadTask.IsCompleted)
            {
                loadTask = LoadCurrentUserAsync();
            }
            return await loadTask;
        }

        public async Task<UserMinDTO?> SetAuthenticatedUserAsync(UserResponseAuthDTO authResponse)
        {
            await tokenStorage.SetTokenAsync(authResponse.token);
            UserId = authResponse.id;
            currentUser = authResponse.user;
            loadTask = null;

            authStateProvider.NotifyUserAuthentication(authResponse.token);
            OnChange?.Invoke();
            return currentUser;
        }

        public async Task LogoutAsync()
        {
            UserId = 0;
            currentUser = null;
            loadTask = null;

            await tokenStorage.ClearTokenAsync();
            authStateProvider.NotifyUserLogout();
            OnChange?.Invoke();
        }

        public async Task<ApiResult<UserProfileDTO>> GetProfileAsync()
        {
            await EnsureUserIdAsync();
            var result = await userApi.GetUserProfileAsync(UserId);
            if (result.IsSuccess)
            {
                ApplyProfile(result.Value);
            }
            return result;
        }

        public async Task<ApiResult<UserProfileDTO>> UpdateProfileAsync(UpdateUserProfileDTO profile)
        {
            await EnsureUserIdAsync();
            var result = await userApi.UpdateUserProfileAsync(UserId, profile);
            if (result.IsSuccess)
            {
                ApplyProfile(result.Value);
            }
            return result;
        }

        public async Task<ApiResult<UserProfileDTO>> UpdateSettingsAsync(UpdateUserSettingsDTO settings)
        {
            await EnsureUserIdAsync();
            var result = await userApi.UpdateUserSettingsAsync(UserId, settings);
            if (result.IsSuccess)
            {
                ApplyProfile(result.Value);
            }
            return result;
        }

        public async Task<ApiResult> ChangePasswordAsync(ChangePasswordDTO password)
        {
            await EnsureUserIdAsync();
            return await userApi.ChangePasswordAsync(UserId, password);
        }

        private async Task EnsureUserIdAsync()
        {
            if (UserId <= 0)
            {
                await GetCurrentUserAsync();
            }
        }

        public void ApplyProfile(UserProfileDTO profile)
        {
            if (profile.Id != UserId)
            {
                return;
            }

            var updated = new UserMinDTO(
                profile.Id,
                profile.first_name,
                profile.last_name,
                profile.email,
                profile.role,
                profile.profile_image_url);

            if (updated == currentUser)
            {
                return;
            }

            currentUser = updated;
            OnChange?.Invoke();
        }

        private async Task<UserMinDTO?> LoadCurrentUserAsync()
        {
            UserMinDTO? loaded;
            try
            {
                loaded = await userApi.getUserByIdAsync(UserId);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                await LogoutAsync();
                return null;
            }
            catch (HttpRequestException)
            {
                loaded = null;
            }

            currentUser ??= loaded;
            OnChange?.Invoke();
            return currentUser;
        }
    }
}
