using System.ComponentModel.DataAnnotations;

namespace Shared.DTO
{

    public record ReservationFullDTO(
        int id,
        int resourceId,
        int userId,
        string? purpose,
        ReservationStatus status_rezervare,
        DateTime start_time,
        DateTime end_time,
        DateTime created_at,
        DateTime? canceled_at,
        int? expected_attendees,
        DateTime? reviewed_at,
        string? rejection_or_cancel_reason
    );

    public record ReservationViewDTO(
        int id,
        int resourceId,
        DateTime start_time,
        DateTime end_time

        );

    public record ReservationCancelDTO(
        int id,
        int resourceId,
        int userId,
        string? reason = null
    );

    public record ReservationCancelResponseDTO(
        int id,
        DateTime canceled_at

    );


    public record ReservationCreateDTO(
        int resourceId,
        int userId,
        string? prupose,
        DateTime start_time,
        DateTime end_time,
        int? expected_attendees
    );

    public record ReservationUpdateDTO(
        int id,
        int resourceId,
        int userId,
        string? purpose,
        ReservationStatus status_rezervare,
        DateTime start_time,
        DateTime end_time
    );

    public record ReservationTimeFrameDTO(
        int id,
        int resorceId,
        ReservationStatus ReservationStatus,
        DateTime start_time,
        DateTime end_time
    );

    public record ReservationApprovalItemDTO(
        int id,
        int resourceId,
        string resourceName,
        string resourceCategory,
        string resourceLocation,
        bool requiresApproval,
        int userId,
        string studentName,
        string studentEmail,
        string? purpose,
        ReservationStatus status_rezervare,
        DateTime start_time,
        DateTime end_time,
        DateTime created_at,
        int? expected_attendees,
        int? approved_by_user_id,
        string? approvedByName,
        DateTime? reviewed_at,
        string? rejection_or_cancel_reason,
        DateTime? canceled_at = null
    );

    public class ReservationReviewRequestDTO
    {
        [StringLength(300, ErrorMessage = "Reason cannot exceed 300 characters.")]
        public string? reason { get; set; }
    }

    public record ResourceBlockDTO(
        int id,
        int resourceId,
        string resourceName,
        int createdByUserId,
        string createdByName,
        DateTime start_time,
        DateTime end_time,
        string? reason,
        DateTime created_at
    );

    public class CreateResourceBlockDTO
    {
        [Required]
        public int resourceId { get; set; }

        [Required]
        public DateTime start_time { get; set; }

        [Required]
        public DateTime end_time { get; set; }

        [StringLength(300, ErrorMessage = "Reason cannot exceed 300 characters.")]
        public string? reason { get; set; }
    }

}