

namespace Shared.DTO
{
    public record ResourcesFullDTO(

            int Id,
            string resource_name,
            int? ParentId,
            Status status,
            string? type,
            bool is_approval_needed,
            DateTime created_at,
            DateTime updated_at,
            DateTime ?deleted_at,
            string ?equipment_model,
            string? description,
            string ?serial_number,
            string ?inventory_code,
            int ?capacity,
            string ?buildingId,
            string? image_url,
            int max_concurrent_bookings,
            int? min_booking_minutes,
            int? max_booking_minutes,
            int? max_bookings_per_user_per_week,
            int? assigned_professor_id = null,
            string? assigned_professor_name = null,
            int? effective_professor_id = null,
            string? effective_professor_name = null
        );

    public class ResourceUpsertDTO
    {
        public bool is_room { get; set; } = true;

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Resource name is required.")]
        [System.ComponentModel.DataAnnotations.StringLength(50, ErrorMessage = "Resource name cannot exceed 50 characters.")]
        public string resource_name { get; set; } = string.Empty;

        public int? ParentId { get; set; }

        [System.ComponentModel.DataAnnotations.EnumDataType(typeof(Status), ErrorMessage = "Unknown resource status.")]
        public Status status { get; set; } = Status.ACTIVE;

        public bool is_approval_needed { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50, ErrorMessage = "Type cannot exceed 50 characters.")]
        public string? type { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "Model cannot exceed 100 characters.")]
        public string? equipment_model { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
        public string? description { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50, ErrorMessage = "Serial number cannot exceed 50 characters.")]
        public string? serial_number { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(30, ErrorMessage = "Inventory code cannot exceed 30 characters.")]
        public string? inventory_code { get; set; }

        public int? capacity { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(20, ErrorMessage = "Building cannot exceed 20 characters.")]
        public string? buildingId { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "Image URL cannot exceed 500 characters.")]
        public string? image_url { get; set; }

        [System.ComponentModel.DataAnnotations.Range(1, 100, ErrorMessage = "Concurrent bookings must be between 1 and 100.")]
        public int max_concurrent_bookings { get; set; } = 1;

        public int? min_booking_minutes { get; set; }
        public int? max_booking_minutes { get; set; }
        public int? max_bookings_per_user_per_week { get; set; }
        public int? assigned_professor_id { get; set; }
    }


    public record ResourcesMinimalDTO(
            int Id,
            string resource_name,
            int? ParentId,
            Status status,
            bool? is_approval_needed,
            string? type,
            string? equipment_model,
            string? description,
            string? serial_number,
            string? inventory_code,
            int? capacity,
            string? buildingId,
            string? image_url
     );


  

    public record ResourcesRoomCreateDTO(

            string resource_name,
            Status status,
            bool is_approval_needed,
            string description,
            int capacity,
            string buildingId

    );

    
    public record ResourcesEquipmentCreateDTO(
          
            string resource_name,
            int ParentId,
            Status status,
            bool is_approval_needed,
            string type,
            string equipment_model,
            string description,
            string serial_number,
            string inventory_code
        );

}
