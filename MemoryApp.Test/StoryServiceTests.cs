using MemoryApp.Data.Entities;
using MemoryApp.Data.Security;
using MemoryApp.Data.Services;
using MemoryApp.Test;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MemoryApp.Test;

// public class StoryServiceTests : InMemoryDatabaseTestBase
// public class StoryServiceTests : FileDatabaseTestBase
// public class StoryServiceTests : ProductionDatabaseTestBase
public class StoryServiceTests : InMemoryDatabaseTestBase
{
    private readonly StoryService service;

    public StoryServiceTests()
    {
        service = new StoryService(Context);
        // Optionally seed data here
    }
    
    // Test retrieving stories when none exist
    [Fact]
    public void GetStories_WhenNoneExist_ShouldReturnNone()
    {
        var stories = service.GetStories();
        Assert.Empty(stories.Data);
    }
    
    // Test retrieving stories when some exist
    [Fact]
    public void GetStoriesWhereSubject_ShouldReturnCorrectStories()
    {
        // Create users
        var creator = new User
        {
            Name = "User 1",
            Email = "creator@example.com",
            Password = Hasher.CalculateHash("pass"),
            Role = UserRole.user,
        };
        Context.Users.Add(creator);
        Context.SaveChanges();

        // Create subject profile
        var subjectProfile = new SubjectProfile
        {
            Name = "Subject 1",
            UserId = creator.Id, // link to creator
        };
        Context.SubjectProfiles.Add(subjectProfile);
        Context.SaveChanges();

        // Create SubjectMember linking creator as subject's member
        var subjectMember = new SubjectMember
        {
            SubjectId = subjectProfile.Id,
            MemberId = creator.Id,
            Role = SubjectRole.creator,
        };
        Context.SubjectMembers.Add(subjectMember);
        Context.SaveChanges();

        // Create story
        var story = new Story
        {
            Title = "Subject Story",
            Body = "Body",
            CreatorId = creator.Id,
            SubjectId = subjectProfile.Id, // link to subject
            CreatedAt = DateTime.UtcNow,
        };
        Context.Stories.Add(story);
        Context.SaveChanges();

        // Query stories where this subject is the story's subject
        var stories = Context.Stories.Where(s => s.SubjectId == subjectProfile.Id).ToList();
        Assert.Single(stories);
        Assert.Equal("Subject Story", stories.First().Title);
    }
    
    // Test adding a story
    [Fact]
    public void AddStory_ShouldAddStoryToDatabase()
    {
        // Arrange
        var creator = new User
        {
            Name = "Creator",
            Email = "creator@example.com",
            Password = Hasher.CalculateHash("password123"),
            Role = UserRole.user,
        };
        var subjectUser = new User
        {
            Name = "Subject",
            Email = "subject@example.com",
            Password = Hasher.CalculateHash("password123"),
            Role = UserRole.user,
        };
        Context.Users.AddRange(creator, subjectUser);
        Context.SaveChanges();

        // Create SubjectProfile for the subject
        var subjectProfile = new SubjectProfile
        {
            UserId = subjectUser.Id,
            Name = subjectUser.Name,
        };
        Context.SubjectProfiles.Add(subjectProfile);
        Context.SaveChanges();

        // Add creator as a member of the subject
        Context.SubjectMembers.Add(
            new SubjectMember
            {
                SubjectId = subjectProfile.Id,
                MemberId = creator.Id,
                Role = SubjectRole.member,
            }
        );
        Context.SaveChanges();

        // Create the story
        var story = new Story
        {
            Title = "New Story",
            Body = "Story body",
            CreatorId = creator.Id,
            SubjectId = subjectProfile.Id,
            CreatedAt = DateTime.UtcNow,
        };

        // Act
        service.AddStory(story);

        // Assert
        var added = Context
            .Stories.Include(s => s.Creator)
            .Include(s => s.Subject)
            .FirstOrDefault(s => s.Id == story.Id);

        Assert.NotNull(added);
        Assert.Equal("New Story", added.Title);
        Assert.Equal(creator.Id, added.CreatorId);
        Assert.Equal(subjectProfile.Id, added.SubjectId);
    }
    
    // Test adding a story where subject is the creator
    [Fact]
    public void AddStory_WhenSubjectCreatesOwnStory_ShouldSucceed()
    {
        // Arrange
        var subjectUser = new User
        {
            Name = "Subject User",
            Email = "subject@test.com",
            Password = Hasher.CalculateHash("password123"),
            Role = UserRole.user,
        };
        Context.Users.Add(subjectUser);
        Context.SaveChanges();

        var subjectProfile = new SubjectProfile
        {
            UserId = subjectUser.Id,
            Name = subjectUser.Name,
        };
        Context.SubjectProfiles.Add(subjectProfile);
        Context.SaveChanges();

        // Link subject as themselves in SubjectMembers
        Context.SubjectMembers.Add(
            new SubjectMember
            {
                SubjectId = subjectProfile.Id,
                MemberId = subjectUser.Id,
                Role = SubjectRole.subject,
            }
        );
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Subject's Own Story",
            Body = "Self-created story",
            CreatorId = subjectUser.Id,
            SubjectId = subjectProfile.Id,
        };

        // Act
        var result = service.AddStory(story);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Subject's Own Story", result.Title);
        Assert.Equal(subjectUser.Id, result.CreatorId);
        Assert.Equal(subjectProfile.Id, result.SubjectId);
    }
    
    // Test updating a story
    [Fact]
    public void UpdateStory_ShouldModifyExistingStory()
    {
        var user = new User
        {
            Name = "User",
            Email = "u@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        Context.Users.Add(user);
        Context.SaveChanges();

        var subject = new SubjectProfile { UserId = user.Id, Name = "Subject" };
        Context.SubjectProfiles.Add(subject);
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Old",
            Body = "Body",
            CreatorId = user.Id,
            SubjectId = subject.Id,
        };
        Context.Stories.Add(story);
        Context.SaveChanges();

        story.Title = "Updated";
        var result = service.UpdateStory(story);

        Assert.Equal("Updated", result.Title);
        Assert.Equal("Updated", Context.Stories.First().Title);
    }
    
    // Test retrieving stories for a specific subject
    [Fact]
    public void GetSubjectStories_ShouldReturnOnlyStoriesForSubject()
    {
        // Arrange
        var subjectUser1 = new User
        {
            Name = "Subject1",
            Email = "subject1@example.com",
            Password = Hasher.CalculateHash("password123"),
            Role = UserRole.user,
        };
        var subjectUser2 = new User
        {
            Name = "Subject2",
            Email = "subject2@example.com",
            Password = Hasher.CalculateHash("password123"),
            Role = UserRole.user,
        };
        var creator = new User
        {
            Name = "Creator",
            Email = "creator@example.com",
            Password = Hasher.CalculateHash("password123"),
            Role = UserRole.user,
        };

        Context.Users.AddRange(subjectUser1, subjectUser2, creator);
        Context.SaveChanges();

        // Create subject profiles
        var subjectProfile1 = new SubjectProfile
        {
            UserId = subjectUser1.Id,
            Name = subjectUser1.Name,
        };
        var subjectProfile2 = new SubjectProfile
        {
            UserId = subjectUser2.Id,
            Name = subjectUser2.Name,
        };
        Context.SubjectProfiles.AddRange(subjectProfile1, subjectProfile2);
        Context.SaveChanges();

        // Create membership so creator can post stories / see them
        Context.SubjectMembers.Add(
            new SubjectMember
            {
                SubjectId = subjectProfile1.Id,
                MemberId = creator.Id,
                Role = SubjectRole.member,
            }
        );
        Context.SaveChanges();

        var story1 = new Story
        {
            Title = "Story 1",
            Body = "This is a test body",
            CreatorId = creator.Id,
            SubjectId = subjectProfile1.Id,
            CreatedAt = DateTime.UtcNow,
        };
        var story2 = new Story
        {
            Title = "Story 2",
            Body = "This is a test body",
            CreatorId = creator.Id,
            SubjectId = subjectProfile2.Id,
            CreatedAt = DateTime.UtcNow,
        };
        Context.Stories.AddRange(story1, story2);
        Context.SaveChanges();

        // Act
        var result = service.GetSubjectStories(creator.Id, subjectProfile1.Id, 1, 10);

        // Assert
        Assert.Single(result.Data);
        Assert.Equal("Story 1", result.Data.First().Title);
    }
    
    // Test retrieving a story by id
    [Fact]
    public void GetStoryById_NonExistent_ShouldReturnNull()
    {
        var result = service.GetStoryById(-1); // invalid id
        Assert.Null(result);
    }
    
    // Test adding a tag to a story
    [Fact]
    public void AddTagToStory_WhenStoryDoesNotExist_ShouldReturnNull()
    {
        var tag = new Tag { Name = Guid.NewGuid().ToString() };
        Context.Tags.Add(tag);
        Context.SaveChanges();

        var result = service.AddTagToStory(999, tag.Id);

        Assert.Null(result);
    }
    
    // Test adding a tag to a story with invalid story id
    [Fact]
    public void AddTagToStory_WithInvalidStoryId_ShouldReturnNull()
    {
        var tag = new Tag { Id = 1, Name = "Invalid" };
        Context.Tags.Add(tag);
        Context.SaveChanges();

        var result = service.AddTagToStory(999, tag.Id); // invalid story
        Assert.Null(result);
    }
    
    // Test adding a tag to a story with invalid tag id
    [Fact]
    public void RemoveTagFromStory_ShouldDeleteLink()
    {
        var user = new User
        {
            Name = "User",
            Email = "u@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        Context.Users.Add(user);
        Context.SaveChanges();

        var subject = new SubjectProfile { UserId = user.Id, Name = "Subject" };
        Context.SubjectProfiles.Add(subject);
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Story",
            Body = "Body",
            CreatorId = user.Id,
            SubjectId = subject.Id,
        };
        var tag = new Tag { Name = "Tag" };
        Context.Stories.Add(story);
        Context.Tags.Add(tag);
        Context.SaveChanges();

        var storyTag = new StoryTag { StoryId = story.Id, TagId = tag.Id };
        Context.StoryTags.Add(storyTag);
        Context.SaveChanges();

        var result = service.RemoveTagFromStory(story.Id, tag.Id);

        Assert.NotNull(result);
        Assert.Empty(Context.StoryTags);
    }
    
    // Test adding a comment to a story
    [Fact]
    public void AddComment_ShouldWorkForMember()
    {
        var user = new User
        {
            Name = "User",
            Email = "u@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        Context.Users.Add(user);
        Context.SaveChanges();

        var subject = new SubjectProfile { UserId = user.Id, Name = "Subject" };
        Context.SubjectProfiles.Add(subject);
        Context.SaveChanges();

        Context.SubjectMembers.Add(
            new SubjectMember
            {
                SubjectId = subject.Id,
                MemberId = user.Id,
                Role = SubjectRole.member,
            }
        );
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Story",
            Body = "Body",
            CreatorId = user.Id,
            SubjectId = subject.Id,
        };
        Context.Stories.Add(story);
        Context.SaveChanges();

        var comment = service.AddComment(story.Id, user.Id, "Nice!");

        Assert.NotNull(comment);
        Assert.Equal("Nice!", comment.Body);
    }
    
    // Test updating a comment
    [Fact]
    public void UpdateComment_ShouldOnlyAllowOwner()
    {
        var user1 = new User
        {
            Name = "User1",
            Email = "u1@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        var user2 = new User
        {
            Name = "User2",
            Email = "u2@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        Context.Users.AddRange(user1, user2);
        Context.SaveChanges();

        var subject = new SubjectProfile { UserId = user1.Id, Name = "Subject" };
        Context.SubjectProfiles.Add(subject);
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Story",
            Body = "Body",
            CreatorId = user1.Id,
            SubjectId = subject.Id,
        };
        Context.Stories.Add(story);
        Context.SaveChanges();

        var comment = new Comment
        {
            StoryId = story.Id,
            UserId = user1.Id,
            Body = "Old",
        };
        Context.Comments.Add(comment);
        Context.SaveChanges();

        var success = service.UpdateComment(comment.Id, user2.Id, "Hack");
        Assert.False(success);

        success = service.UpdateComment(comment.Id, user1.Id, "New");
        Assert.True(success);
        Assert.Equal("New", Context.Comments.First().Body);
    }

    // Test deleting a comment  
    [Fact]
    public void DeleteComment_ShouldOnlyAllowOwner()
    {
        var user = new User
        {
            Name = "User",
            Email = "u@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        Context.Users.Add(user);
        Context.SaveChanges();

        var subject = new SubjectProfile { UserId = user.Id, Name = "Subject" };
        Context.SubjectProfiles.Add(subject);
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Story",
            Body = "Body",
            CreatorId = user.Id,
            SubjectId = subject.Id,
        };
        Context.Stories.Add(story);
        Context.SaveChanges();

        var comment = new Comment
        {
            StoryId = story.Id,
            UserId = user.Id,
            Body = "Delete me",
        };
        Context.Comments.Add(comment);
        Context.SaveChanges();

        var success = service.DeleteComment(comment.Id, user.Id);
        Assert.True(success);
        Assert.Empty(Context.Comments);
    }
    
    // Test retrieving the story id for a comment
    [Fact]
    public void GetStoryIdForComment_ShouldReturnCorrectStoryId()
    {
        var user = new User
        {
            Name = "User",
            Email = "u@test.com",
            Password = "pw",
            Role = UserRole.user,
        };
        Context.Users.Add(user);
        Context.SaveChanges();

        var subject = new SubjectProfile { UserId = user.Id, Name = "Subject" };
        Context.SubjectProfiles.Add(subject);
        Context.SaveChanges();

        var story = new Story
        {
            Title = "Story",
            Body = "Body",
            CreatorId = user.Id,
            SubjectId = subject.Id,
        };
        Context.Stories.Add(story);
        Context.SaveChanges();

        var comment = new Comment
        {
            StoryId = story.Id,
            UserId = user.Id,
            Body = "Test",
        };
        Context.Comments.Add(comment);
        Context.SaveChanges();

        var storyId = service.GetStoryIdForComment(comment.Id);

        Assert.Equal(story.Id, storyId);
    }
}
