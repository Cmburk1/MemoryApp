using System.Linq;
using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using MemoryApp.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Test;

public class SubjectServiceTests : InMemoryDatabaseTestBase
{
    private readonly ISubjectService service;

    public SubjectServiceTests()
    {
        service = new SubjectService(Context);
    }

    // ---------------- Helpers ----------------
    private User CreateUser(
        string name,
        string email,
        string password = "password",
        UserRole role = UserRole.user
    )
    {
        var user = new User
        {
            Name = name,
            Email = email,
            Password = password,
            Role = role,
        };
        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    // ---------------- Tests ----------------

    // Create a subject when it does not already exist
    [Fact]
    public void CreateSubject_WhenNotExists_ShouldCreateSubjectProfileAndMember()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var profile = new SubjectProfile
        {
            Name = "Alice's Subject",
            DateOfBirth = new DateTime(1980, 1, 1), // required fields if any
            Description = "Test subject",
        };

        // Act
        var result = service.CreateSubject(
            profile,
            creator.Id,
            "subjectUser@example.com",
            "subjectPass"
        );
        // Assert
        Assert.NotNull(result);

        // SubjectProfile should be tied to the new subject user
        var subjectUser = Context.Users.FirstOrDefault(u => u.Id == result.UserId);
        Assert.NotNull(subjectUser);
        Assert.Equal("Alice's Subject", result.Name);

        // Subject should have both members: creator + subject
        Assert.NotEmpty(result.Members);
        Assert.Contains(
            result.Members,
            m => m.MemberId == creator.Id && m.Role == SubjectRole.creator
        );
        Assert.Contains(
            result.Members,
            m => m.MemberId == subjectUser.Id && m.Role == SubjectRole.subject
        );
    }

    // Attempt to create a subject that already exists (by name)
    [Fact]
    public void CreateSubject_WhenAlreadyExists_ShouldReturnNull()
    {
        var creator = CreateUser("Bob Creator", "bob@example.com");

        var profile1 = new SubjectProfile
        {
            Name = "Alice Subject",
            DateOfBirth = new DateTime(1980, 1, 1),
            Description = "First subject",
        };

        var subject1 = service.CreateSubject(
            profile1,
            creator.Id,
            "alice@example.com",
            "hashedpassword"
        );
        Assert.NotNull(subject1);

        var profile2 = new SubjectProfile
        {
            Name = "Alice Subject", // same name
            DateOfBirth = new DateTime(1980, 1, 1),
            Description = "Duplicate subject",
        };

        var subject2 = service.CreateSubject(
            profile2,
            creator.Id,
            "alice@example.com",
            "hashedpassword"
        );

        Assert.Null(subject2);
    }

    // Retrieve a subject that exists
    [Fact]
    public void GetSubject_WhenExists_ShouldReturnSubject()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var profile = new SubjectProfile
        {
            Name = "Subject1",
            DateOfBirth = new DateTime(1990, 1, 1),
            Description = "Sample subject",
        };

        var subject = service.CreateSubject(
            profile,
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var result = service.GetSubject(subject.Id);

        Assert.NotNull(result);
        Assert.Equal(subject.Id, result.Id);
    }

    // Attempt to retrieve a subject that does not exist
    [Fact]
    public void GetSubject_WhenNotExists_ShouldReturnNull()
    {
        // Act
        var result = service.GetSubject(999);

        // Assert
        Assert.Null(result);
    }

    // Retrieve all subjects
    [Fact]
    public void GetAllSubjects_ShouldReturnAllSubjects()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );
        service.CreateSubject(
            new SubjectProfile { Name = "Subject2", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s2@example.com",
            "hashedpassword"
        );

        var subjects = service.GetAllSubjects().ToList();

        Assert.True(subjects.Count >= 2);
    }

    // Retrieve subjects for a user who is a member
    [Fact]
    public void GetSubjects_WhenUserIsMember_ShouldReturnSubjects()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var s1 = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );
        var s2 = service.CreateSubject(
            new SubjectProfile { Name = "Subject2", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s2@example.com",
            "hashedpassword"
        );

        var result = service.GetSubjects(creator.Id);

        Assert.True(result.Data.Count >= 2);
        Assert.Contains(result.Data, s => s.Id == s1.Id);
        Assert.Contains(result.Data, s => s.Id == s2.Id);
    }

    // Retrieve subjects for a user who is not a member of any subjects
    [Fact]
    public void DeleteSubject_WhenExists_ShouldRemoveSubject()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var success = service.DeleteSubject(subject.Id);

        Assert.True(success);
        Assert.Null(Context.SubjectProfiles.FirstOrDefault(s => s.Id == subject.Id));
    }

    // Attempt to delete a subject that does not exist
    [Fact]
    public void DeleteSubject_WhenNotExists_ShouldReturnFalse()
    {
        var result = service.DeleteSubject(999);
        Assert.False(result);
    }

    // Retrieve a specific subject member
    [Fact]
    public void GetSubjectMember_WhenExists_ShouldReturnMember()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var member = service.GetSubjectMember(subject.Id, creator.Id);

        Assert.NotNull(member);
        Assert.Equal(creator.Id, member.MemberId);
    }

    // Attempt to retrieve a subject member that does not exist
    [Fact]
    public void GetSubjectMembers_WhenFilteredByRole_ShouldReturnOnlyThatRole()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var members = service.GetSubjectMembers(subject.Id, SubjectRole.creator).ToList();

        Assert.Single(members);
        Assert.Equal(SubjectRole.creator, members.First().Role);
    }

    // Remove a member from a subject
    [Fact]
    public void RemoveMemberFromSubject_WhenExists_ShouldRemove()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var removed = service.RemoveMemberFromSubject(subject.Id, creator.Id);

        Assert.True(removed);
        Assert.Null(Context.SubjectMembers.FirstOrDefault(sm => sm.MemberId == creator.Id));
    }

    // Attempt to remove a member who is not part of the subject
    [Fact]
    public void UpdateMemberRole_WhenExists_ShouldUpdateRole()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var updated = service.UpdateMemberRole(subject.Id, creator.Id, SubjectRole.member);

        Assert.True(updated);
        var member = Context.SubjectMembers.First(sm => sm.MemberId == creator.Id);
        Assert.Equal(SubjectRole.member, member.Role);
    }

    // Attempt to update the role of a member who is not part of the subject
    [Fact]
    public void CreateInvite_WhenCreator_ShouldSucceed()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "subject1@example.com",
            "hashedpassword"
        );

        var invite = service.CreateInvite(subject.Id, creator.Id, "bob@example.com");

        Assert.NotNull(invite);
        Assert.Equal(subject.Id, invite.SubjectId);
    }

    // Attempt to create an invite by a user who is not the creator
    [Fact]
    public void CreateInvite_WhenNotCreator_ShouldReturnNull()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "subject1@example.com",
            "hashedpassword"
        );
        var randomUser = CreateUser("Eve", "eve@example.com");

        var invite = service.CreateInvite(subject.Id, randomUser.Id, "bob@example.com");

        Assert.Null(invite);
    }

    // Retrieve an invite by its token
    [Fact]
    public void GetInviteByToken_WhenValid_ShouldReturnInvite()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "subject1@example.com",
            "hashedpassword"
        );
        var invite = service.CreateInvite(subject.Id, creator.Id, "bob@example.com");

        var result = service.GetInviteByToken(invite.Token);

        Assert.NotNull(result);
        Assert.Equal(invite.Id, result.Id);
    }

    // Attempt to retrieve an invite with an invalid token
    [Fact]
    public void GetInvitesForSubject_ShouldReturnInvites()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "subject1@example.com",
            "hashedpassword"
        );

        service.CreateInvite(subject.Id, creator.Id, "bob@example.com");
        service.CreateInvite(subject.Id, creator.Id, "eve@example.com");

        var invites = service.GetInvitesForSubject(subject.Id);

        Assert.Equal(2, invites.Count());
    }

    // Retrieve all members for a subject
    [Fact]
    public void GetMembers_ShouldReturnAllMembersForSubject()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var members = service.GetMembers(subject.Id);

        Assert.NotEmpty(members);
        Assert.Contains(members, m => m.MemberId == creator.Id);
    }

    // Attempt to accept an invite with a valid token
    [Fact]
    public void AcceptInvite_WhenValid_ShouldAddMember()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var invite = service.CreateInvite(subject.Id, creator.Id, "bob@example.com");
        var newUser = CreateUser("Bob", "bob@example.com");

        var accepted = service.AcceptInvite(invite.Token, newUser.Id);

        Assert.True(accepted);
        Assert.NotNull(Context.SubjectMembers.FirstOrDefault(sm => sm.MemberId == newUser.Id));
    }

    // Attempt to accept an invite with an invalid token
    [Fact]
    public void AcceptInvite_WhenAlreadyMember_ShouldReturnFalse()
    {
        var creator = CreateUser("Alice", "alice@example.com");

        var subject = service.CreateSubject(
            new SubjectProfile { Name = "Subject1", DateOfBirth = DateTime.UtcNow },
            creator.Id,
            "s1@example.com",
            "hashedpassword"
        );

        var invite = service.CreateInvite(subject.Id, creator.Id, "bob@example.com");

        var acceptedFirst = service.AcceptInvite(invite.Token, creator.Id); // already a member
        Assert.False(acceptedFirst);
    }
}
