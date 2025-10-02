using MemoryApp.Data.Entities;

public class SubjectProfile
{
    public int Id { get; set; }

    public string Name { get; set; }

    public int UserId { get; set; } // FK to User
    public User User { get; set; }
    public DateTime DateOfBirth { get; set; }

    public MaritalStatus MaritalStatus { get; set; }

    public string Description { get; set; }

    public string Diagnosis { get; set; }

    public string ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public IList<Story> StoriesWhereSubject { get; set; }

    public IList<SubjectInvite> Invites { get; set; } = new List<SubjectInvite>();

    // Members of this subject (navigation for convenience)
    public IList<SubjectMember> Members { get; set; } = new List<SubjectMember>();
}
