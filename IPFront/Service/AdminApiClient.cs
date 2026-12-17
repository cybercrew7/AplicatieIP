using System.Net.Http.Json;
using Shared;
using Shared.DTO;

namespace IPFront.Service
{
    /// <summary>
    /// Management API calls for Admins and Professors. Every method returns an <see cref="ApiResult{T}"/> or
    /// <see cref="ApiResult"/> so the management workspace can surface server messages directly.
    /// </summary>
    public class AdminApiClient
    {
        private readonly HttpClient http;

        public AdminApiClient(HttpClient _http)
        {
            http = _http;
        }

        // ---------------- Reservations & Approvals ----------------

        public Task<ApiResult<List<ReservationApprovalItemDTO>>> GetApprovalQueueAsync(ReservationStatus? status = null)
        {
            var url = status.HasValue
                ? $"api/Reservation/approvals?status={status.Value}"
                : "api/Reservation/approvals";
            return UserApiClient.SendAsync<List<ReservationApprovalItemDTO>>(() => http.GetAsync(url), default);
        }

        public Task<ApiResult<ReservationApprovalItemDTO>> ApproveReservationAsync(int id, string? note = null)
            => UserApiClient.SendAsync<ReservationApprovalItemDTO>(
                () => http.PostAsJsonAsync($"api/Reservation/{id}/approve", new ReservationReviewRequestDTO { reason = note }), default);

        public Task<ApiResult<ReservationApprovalItemDTO>> RejectReservationAsync(int id, string reason)
            => UserApiClient.SendAsync<ReservationApprovalItemDTO>(
                () => http.PostAsJsonAsync($"api/Reservation/{id}/reject", new ReservationReviewRequestDTO { reason = reason }), default);

        public Task<ApiResult<ReservationCancelResponseDTO>> CancelReservationAsync(ReservationCancelDTO dto)
            => UserApiClient.SendAsync<ReservationCancelResponseDTO>(
                () => http.PostAsJsonAsync("api/Reservation/cancel", dto), default);

        // ---------------- Resources & Availability ----------------

        public Task<ApiResult<List<ResourcesFullDTO>>> GetAllResourcesAsync()
            => UserApiClient.SendAsync<List<ResourcesFullDTO>>(() => http.GetAsync("api/Resources/getAll"), default);

        public Task<ApiResult<ResourcesFullDTO>> SetResourceStatusAsync(int id, Status status)
            => UserApiClient.SendAsync<ResourcesFullDTO>(
                () => http.PutAsJsonAsync($"api/Resources/{id}/status", new ResourceStatusUpdateDTO { status = status }), default);

        public Task<ApiResult<ResourcesFullDTO>> CreateManagedResourceAsync(ResourceUpsertDTO dto)
            => UserApiClient.SendAsync<ResourcesFullDTO>(
                () => http.PostAsJsonAsync("api/Resources/manage", dto), default);

        public Task<ApiResult<ResourcesFullDTO>> UpdateManagedResourceAsync(int id, ResourceUpsertDTO dto)
            => UserApiClient.SendAsync<ResourcesFullDTO>(
                () => http.PutAsJsonAsync($"api/Resources/{id}", dto), default);

        public Task<ApiResult> DeleteResourceAsync(int id)
            => SendNoContentAsync(() => http.DeleteAsync($"api/Resources/{id}"));

        // ---------------- Blocked Intervals ----------------

        public Task<ApiResult<List<ResourceBlockDTO>>> GetManagedBlocksAsync(int? resourceId = null)
        {
            var url = resourceId.HasValue
                ? $"api/Resources/blocks?resourceId={resourceId.Value}"
                : "api/Resources/blocks";
            return UserApiClient.SendAsync<List<ResourceBlockDTO>>(() => http.GetAsync(url), default);
        }

        public Task<ApiResult<ResourceBlockDTO>> CreateResourceBlockAsync(int resourceId, CreateResourceBlockDTO dto)
            => UserApiClient.SendAsync<ResourceBlockDTO>(
                () => http.PostAsJsonAsync($"api/Resources/{resourceId}/blocks", dto), default);

        public Task<ApiResult> DeleteResourceBlockAsync(int blockId)
            => SendNoContentAsync(() => http.DeleteAsync($"api/Resources/blocks/{blockId}"));

        // ---------------- Users & Booking Snooze (Admin) ----------------

        public Task<ApiResult<List<AdminUserDTO>>> GetAdminUsersAsync()
            => UserApiClient.SendAsync<List<AdminUserDTO>>(() => http.GetAsync("api/User/manage"), default);

        public Task<ApiResult<UserMinDTO>> SetUserRoleAsync(int id, Role role)
            => UserApiClient.SendAsync<UserMinDTO>(
                () => http.PutAsJsonAsync($"api/User/{id}/role", new UserRoleUpdateDTO { role = role }), default);

        public Task<ApiResult<AdminUserDTO>> SetUserSnoozeAsync(int id, UserSnoozeUpdateDTO dto)
            => UserApiClient.SendAsync<AdminUserDTO>(
                () => http.PutAsJsonAsync($"api/User/{id}/snooze", dto), default);

        private static async Task<ApiResult> SendNoContentAsync(Func<Task<HttpResponseMessage>> send)
        {
            HttpResponseMessage response;
            try
            {
                response = await send();
            }
            catch (HttpRequestException)
            {
                return ApiResult.Failure(null, new ApiErrorDTO { title = "Could not reach the server. Check your connection and try again." });
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    return ApiResult.Success(response.StatusCode);
                }

                var text = (await response.Content.ReadAsStringAsync()).Trim();
                return ApiResult.Failure(response.StatusCode, new ApiErrorDTO
                {
                    status = (int)response.StatusCode,
                    title = string.IsNullOrWhiteSpace(text) || text.StartsWith('{')
                        ? $"Request failed ({(int)response.StatusCode})."
                        : text
                });
            }
        }
    }
}
