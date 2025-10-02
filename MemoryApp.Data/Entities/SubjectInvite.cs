using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MemoryApp.Data.Entities
{
    public class SubjectInvite
    {
        public int Id { get; set; }

        [Required]
        public int SubjectId { get; set; }
        public SubjectProfile Subject { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Token { get; set; }

        [Required]
        public int InvitedByUserId { get; set; } // who sent the invite
        public User InvitedByUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? AcceptedAt { get; set; }

        public DateTime? DeclinedAt { get; set; }
    }
}
