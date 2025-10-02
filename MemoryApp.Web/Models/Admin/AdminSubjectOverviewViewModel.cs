using System;
using MemoryApp.Data.Entities;

namespace MemoryApp.Web.Models.Admin
{
    public class AdminSubjectOverviewViewModel
    {
        public int SubjectUserId { get; set; }
        public string SubjectName { get; set; }
        public int MemberCount { get; set; }
        public string Members { get; set; }
        public int InviteCount { get; set; }
        public DateTime DateCreated { get; set; }
    }
}
