using System;

namespace MemoryApp.Web.Models.Admin
{
    public class SubjectMemberViewModel
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string Role { get; set; }
        public DateTime DateEnrolled { get; set; }
    }
}
