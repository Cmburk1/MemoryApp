namespace MemoryApp.Web.Models.Admin
{
    public class AdminUserViewModel
    {
        public int Id { get; set; } // Primary key
        public string Name { get; set; } // Display name
        public string Email { get; set; } // Email address
        public string Role { get; set; } // Role (admin, manager, guest, etc.)
        public DateTime CreatedAt { get; set; } // When user account was created

        public List<UserSubjectInfo> Subjects { get; set; } = new();
    }

    public class UserSubjectInfo
    {
        public int SubjectId { get; set; }
        public string SubjectName { get; set; }
        public DateTime DateEnrolled { get; set; }
    }
}
