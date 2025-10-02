using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MemoryApp.Data.Entities;

// User roles

public enum UserRole
{
    admin,
    user,
}

public enum SubjectRole
{
    subject,
    creator,
    member,
    guest,
}

public enum MaritalStatus
{
    single,
    married,
    divorced,
    widowed,
}

public class User
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; }

    [Required]
    public string Email { get; set; }

    [Required]
    public string Password { get; set; }

    // User role within the application
    public UserRole Role { get; set; } = UserRole.user;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CreatorId { get; set; }

    [InverseProperty("Creator")]
    public ICollection<Story> StoriesCreated { get; set; } = new List<Story>();

    // Subject memberships where this user is the member
    [InverseProperty("Member")]
    public ICollection<SubjectMember> SubjectMemberships { get; set; } = new List<SubjectMember>();

    // Subject memberships where this user is the subject
    [InverseProperty("User")]
    public ICollection<SubjectProfile> OwnedSubjects { get; set; } = new List<SubjectProfile>();

    // Comments made by this user
    [InverseProperty("User")]
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();

    // Invites sent by this user
    [InverseProperty("InvitedByUser")]
    public ICollection<SubjectInvite> InvitesSent { get; set; } = new List<SubjectInvite>();
}
