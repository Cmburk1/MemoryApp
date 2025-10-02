using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MemoryApp.Data.Entities
{
    public class Comment
    {
        public int Id { get; set; }

        [Required]
        public string Body { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Foreign keys
        public int StoryId { get; set; }
        public int UserId { get; set; }

        // Navigation properties
        [ForeignKey("StoryId")]
        public Story Story { get; set; }

        [ForeignKey("UserId")]
        public User User { get; set; }
    }
}
