using System.Collections.Generic;
using System.Linq;
using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Data.Services;

public class StoryService : IStoryService
{
    private readonly DatabaseContext _db;

    public StoryService(DatabaseContext db)
    {
        _db = db;
    }

    // Get all stories with pagination, including related data
    public Paged<Story> GetStories(int page = 1, int size = 10)
    {
        return _db
            .Stories.Include(s => s.Creator)
            .Include(s => s.Subject)
            .OrderByDescending(s => s.CreatedAt)
            .ToPaged(page, size);
    }

    // Get a single story by ID, including related data
    public Story GetStoryById(int id)
    {
        return _db
            .Stories.Include(s => s.Creator)
            .Include(s => s.Subject)
            .Include(s => s.StoryTags)
            .ThenInclude(st => st.Tag)
            .Include(s => s.Comments)
            .ThenInclude(c => c.User)
            .Include(s => s.MediaFiles)
            .FirstOrDefault(s => s.Id == id);
    }

    // Get stories for a user, including those they created and those linked to subjects they are members of
    public Paged<Story> GetStoriesForUser(int userId, int page = 1, int size = 10)
    {
        // Get all subject IDs where this user has a membership
        var subjectIds = _db
            .SubjectMembers.Where(sm => sm.MemberId == userId)
            .Select(sm => sm.SubjectId)
            .Distinct()
            .ToList();

        return _db
            .Stories.Include(s => s.Creator)
            .Include(s => s.Subject)
            .Include(s => s.StoryTags)
            .ThenInclude(st => st.Tag)
            .Where(s =>
                s.CreatorId == userId
                || // user created it
                subjectIds.Contains(s.SubjectId)
            ) // OR user is member of subject
            .OrderByDescending(s => s.CreatedAt)
            .ToPaged(page, size);
    }

    // Get stories for a specific subject that the user is a member of
    public Paged<Story> GetSubjectStories(int userId, int subjectId, int page = 1, int size = 10)
    {
        var userSubjectIds = _db
            .SubjectMembers.Where(sm => sm.MemberId == userId)
            .Select(sm => sm.SubjectId)
            .ToList();

        return _db
            .Stories.Include(s => s.Subject)
            .Include(s => s.Creator)
            .Where(s => userSubjectIds.Contains(s.SubjectId))
            .Include(s => s.StoryTags)
            .ThenInclude(st => st.Tag)
            .OrderByDescending(s => s.CreatedAt)
            .ToPaged(page, size);
    }

    // Add a new story with validation based on user roles and relationships
    public Story AddStory(Story story)
    {
        // Fetch the user creating the story
        var creator = _db.Users.Find(story.CreatorId);
        if (creator == null)
            return null;

        // Admins cannot create stories
        if (creator.Role == UserRole.admin)
        {
            return null;
        }

        // If creator is the subject themselves, allow creation
        if (story.CreatorId == story.SubjectId)
        {
            // Subjects can create stories about themselves
        }
        else
        {
            // Validate that the creator has a relationship with the subject
            var relationship = _db.SubjectMembers.FirstOrDefault(sm =>
                sm.SubjectId == story.SubjectId && sm.MemberId == story.CreatorId
            );

            if (relationship == null)
            {
                return null; // Creator doesn't have a relationship with the subject
            }

            // Validate that the creator is not a guest (guests are read-only)
            if (relationship.Role == SubjectRole.guest)
            {
                return null; // Guests cannot create stories
            }
        }

        _db.Stories.Add(story);
        _db.SaveChanges();

        // Return the created story with related data
        return GetStoryById(story.Id);
    }

    // Update an existing story
    public Story UpdateStory(Story story)
    {
        _db.Stories.Update(story);
        _db.SaveChanges();
        return story;
    }

    // Add a tag to a story
    public Story AddTagToStory(int storyId, int tagId)
    {
        var story = _db.Stories.FirstOrDefault(s => s.Id == storyId);
        var tag = _db.Tags.FirstOrDefault(t => t.Id == tagId);

        if (story == null || tag == null)
        {
            return null; // Story or tag doesn't exist
        }

        // Check if relationship already exists
        var existingStoryTag = _db.StoryTags.FirstOrDefault(st =>
            st.StoryId == storyId && st.TagId == tagId
        );

        if (existingStoryTag != null)
        {
            return null; // Relationship already exists
        }

        var storyTag = new StoryTag { StoryId = storyId, TagId = tagId };

        _db.StoryTags.Add(storyTag);
        _db.SaveChanges();

        // Return the story with updated tags
        return GetStoryById(storyId);
    }

    // Remove a tag from a story
    public Story RemoveTagFromStory(int storyId, int tagId)
    {
        var storyTag = _db.StoryTags.FirstOrDefault(st =>
            st.StoryId == storyId && st.TagId == tagId
        );

        if (storyTag == null)
        {
            return null; // Relationship doesn't exist
        }

        _db.StoryTags.Remove(storyTag);
        _db.SaveChanges();

        // Return the story with updated tags
        return GetStoryById(storyId);
    }

    // Get all stories linked to subjects that the user is a member of
    public Paged<Story> GetStoriesForUserSubjects(int userId, int page = 1, int size = 10)
    {
        // Get all subject IDs where this user has a membership (creator, member, etc.)
        var subjectIds = _db
            .SubjectMembers.Where(sm => sm.MemberId == userId)
            .Select(sm => sm.SubjectId)
            .Distinct()
            .ToList();

        // Get all stories linked to these subjects, ordered by created date
        var stories = _db
            .Stories.Include(s => s.Creator)
            .Include(s => s.Subject)
            .Where(s => subjectIds.Contains(s.SubjectId))
            .OrderByDescending(s => s.CreatedAt);

        return stories.ToPaged(page, size);
    }

    // Add a comment to a story with validation based on user roles and relationships
    public Comment AddComment(int storyId, int userId, string body)
    {
        var user = _db.Users.FirstOrDefault(u => u.Id == userId);
        if (user == null)
            return null;

        // Admins cannot comment
        if (user.Role == UserRole.admin)
            return null;
        
        // checks if creator is creating the story about themselves
        var story = _db.Stories.FirstOrDefault(s => s.Id == storyId);
        if (story == null)
            return null;

        // If the user is not the subject, check their relationship
        if (story.SubjectId != userId)
        {
            var relationship = _db.SubjectMembers.FirstOrDefault(sm =>
                sm.SubjectId == story.SubjectId && sm.MemberId == userId
            );

            if (relationship == null || relationship.Role == SubjectRole.guest)
            {
                return null; // Guests and unrelated users blocked
            }
        }

        var comment = new Comment
        {
            StoryId = storyId,
            UserId = userId,
            Body = body,
        };

        _db.Comments.Add(comment);
        _db.SaveChanges();

        return comment;
    }

    // Update an existing comment
    public bool UpdateComment(int commentId, int userId, string body)
    {
        var comment = _db.Comments.FirstOrDefault(c => c.Id == commentId);
        if (comment == null)
            return false;

        if (comment.UserId != userId)
            return false; // only the owner can update

        comment.Body = body;
        _db.SaveChanges();
        return true;
    }

    // Delete a comment by its ID, ensuring only the owner can delete it
    public bool DeleteComment(int commentId, int userId)
    {
        var comment = _db.Comments.FirstOrDefault(c => c.Id == commentId);
        if (comment == null)
            return false;

        // Only the comment owner can delete their comment
        if (comment.UserId != userId)
            return false;

        _db.Comments.Remove(comment);
        _db.SaveChanges();
        return true;
    }

    // Get the story ID associated with a specific comment
    public int? GetStoryIdForComment(int commentId)
    {
        return _db
            .Comments.Where(c => c.Id == commentId)
            .Select(c => (int?)c.StoryId)
            .FirstOrDefault();
    }
}
