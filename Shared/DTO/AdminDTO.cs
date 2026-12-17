using System.ComponentModel.DataAnnotations;

namespace Shared.DTO
{
    // ---------------------------------------------------------------------
    // Admin-only write models (approve/reject bookings, resource status, roles).
    // ---------------------------------------------------------------------

    /// <summary>Body of POST api/Reservation/{id}/approve and /reject.</summary>
    public class ReservationReviewDTO
    {
        /// <summary>Required when rejecting; shown to the user who made the booking.</summary>
        [StringLength(300, ErrorMessage = "The reason cannot exceed 300 characters.")]
        public string? reason { get; set; }
    }

    /// <summary>Body of PUT api/Resources/{id}/status.</summary>
    public class ResourceStatusUpdateDTO
    {
        [EnumDataType(typeof(Status), ErrorMessage = "Unknown resource status.")]
        public Status status { get; set; }
    }

    /// <summary>Body of PUT api/User/{id}/role.</summary>
    public class UserRoleUpdateDTO
    {
        [EnumDataType(typeof(Role), ErrorMessage = "Unknown role.")]
        public Role role { get; set; }
    }

    /// <summary>User summary shown in the Admin management tab (including booking snooze state).</summary>
    public record AdminUserDTO(
        int Id,
        string first_name,
        string last_name,
        string email,
        string user_name,
        Role role,
        string? profile_image_url,
        DateTime? booking_banned_until,
        string? booking_ban_reason,
        DateTime last_time_active_at
    );

    /// <summary>Body of PUT api/User/{id}/snooze (null <see cref="banned_until"/> clears the snooze).</summary>
    public class UserSnoozeUpdateDTO
    {
        public DateTime? banned_until { get; set; }

        [StringLength(300, ErrorMessage = "Reason cannot exceed 300 characters.")]
        public string? reason { get; set; }
    }
}
