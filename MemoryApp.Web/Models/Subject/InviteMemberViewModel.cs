using System.ComponentModel.DataAnnotations;

namespace MemoryApp.Web.Models.Subject
{
    public class InviteMemberViewModel
    {
        public int SubjectId { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }
    }
}
