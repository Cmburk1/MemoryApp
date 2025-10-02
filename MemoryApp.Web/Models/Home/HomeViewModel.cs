using System.Collections.Generic;
using MemoryApp.Data.Entities;

namespace MemoryApp.Web.Models.Home
{
    public class HomeViewModel
    {
        // Admin counts (optional)
        public int? UserCount { get; set; }
        public int? SubjectCount { get; set; }

        // Pending invites for the logged-in user
        public List<SubjectInvite> PendingInvites { get; set; } = new List<SubjectInvite>();
    }
}
