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
        [StringLength(500, ErrorMessage = "The reason cannot exceed 500 characters.")]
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
}
