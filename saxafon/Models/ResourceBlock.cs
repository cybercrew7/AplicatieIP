using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace saxafon.Models
{
    [Index(nameof(ResourceId), nameof(start_time), nameof(end_time))]
    public class ResourceBlock
    {
        [Key]
        public int Id { get; set; }

        public int ResourceId { get; set; }
        public Resources Resource { get; set; } = null!;

        public int CreatedByUserId { get; set; }
        public User CreatedByUser { get; set; } = null!;

        public DateTime start_time { get; set; }
        public DateTime end_time { get; set; }

        [MaxLength(300)]
        public string? reason { get; set; }

        public DateTime created_at { get; set; }
    }
}
