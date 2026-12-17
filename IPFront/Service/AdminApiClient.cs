using System.Net.Http.Json;
using Shared;
using Shared.DTO;

namespace IPFront.Service
{
    /// <summary>
    /// Admin-only API calls. Every method returns an <see cref="ApiResult{T}"/> so the admin
    /// panel can show the server's message (e.g. "Only pending reservations can be reviewed")
    /// instead of throwing.
    /// </summary>
    public class AdminApiClient
    {
        private readonly HttpClient http;

        public AdminApiClient(HttpClient _http)
        {
            http = _http;
        }

        // ---------------- Reservations ----------------

        public Task<ApiResult<List<ReservationFullDTO>>> GetAllReservationsAsync()
            => UserApiClient.SendAsync<List<ReservationFullDTO>>(() => http.GetAsync("api/Reservation/getAll"), default);

        public Task<ApiResult<ReservationFullDTO>> ApproveReservationAsync(int id)
            => UserApiClient.SendAsync<ReservationFullDTO>(
                () => http.PostAsJsonAsync($"api/Reservation/{id}/approve", new ReservationReviewDTO()), default);

        public Task<ApiResult<ReservationFullDTO>> RejectReservationAsync(int id, string reason)
            => UserApiClient.SendAsync<ReservationFullDTO>(
                () => http.PostAsJsonAsync($"api/Reservation/{id}/reject", new ReservationReviewDTO { reason = reason }), default);

        // ---------------- Resources ----------------

        public Task<ApiResult<List<ResourcesFullDTO>>> GetAllResourcesAsync()
            => UserApiClient.SendAsync<List<ResourcesFullDTO>>(() => http.GetAsync("api/Resources/getAll"), default);

        public Task<ApiResult<ResourcesFullDTO>> SetResourceStatusAsync(int id, Status status)
            => UserApiClient.SendAsync<ResourcesFullDTO>(
                () => http.PutAsJsonAsync($"api/Resources/{id}/status", new ResourceStatusUpdateDTO { status = status }), default);

        public Task<ApiResult<ResourcesMinimalDTO>> CreateRoomAsync(ResourcesRoomCreateDTO room)
            => UserApiClient.SendAsync<ResourcesMinimalDTO>(() => http.PostAsJsonAsync("api/Resources/createroom", room), default);

        public Task<ApiResult<ResourcesMinimalDTO>> CreateEquipmentAsync(ResourcesEquipmentCreateDTO equipment)
            => UserApiClient.SendAsync<ResourcesMinimalDTO>(() => http.PostAsJsonAsync("api/Resources/createEquipment", equipment), default);

        // ---------------- Users ----------------

        public Task<ApiResult<List<UserMinDTO>>> GetUsersAsync()
            => UserApiClient.SendAsync<List<UserMinDTO>>(() => http.GetAsync("api/User/getUser"), default);

        public Task<ApiResult<UserMinDTO>> SetUserRoleAsync(int id, Role role)
            => UserApiClient.SendAsync<UserMinDTO>(
                () => http.PutAsJsonAsync($"api/User/{id}/role", new UserRoleUpdateDTO { role = role }), default);
    }
}
