using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Data.Services;

public class TagService : ITagService
{
    private readonly DatabaseContext _db;

    public TagService(DatabaseContext db)
    {
        _db = db;
    }

    // Tag CRUD operations
    public Tag CreateTag(string name)
    {
        // Check if tag with same name already exists
        var existingTag = _db.Tags.FirstOrDefault(t => t.Name.ToLower() == name.ToLower());
        if (existingTag != null)
        {
            return null; // Tag already exists
        }

        var tag = new Tag { Name = name };
        _db.Tags.Add(tag);
        _db.SaveChanges();
        return tag;
    }

    public bool UpdateTag(int tagId, string newName)
    {
        var tag = _db.Tags.FirstOrDefault(t => t.Id == tagId);
        if (tag == null)
        {
            return false; // Tag doesn't exist
        }

        // Check if another tag with the new name already exists
        var existingTag = _db.Tags.FirstOrDefault(t =>
            t.Name.ToLower() == newName.ToLower() && t.Id != tagId
        );
        if (existingTag != null)
        {
            return false; // Another tag with this name already exists
        }

        tag.Name = newName;
        _db.SaveChanges();
        return true;
    }

    public bool DeleteTag(int tagId)
    {
        var tag = _db.Tags.Include(t => t.StoryTags).FirstOrDefault(t => t.Id == tagId);

        if (tag == null)
        {
            return false; // Tag doesn't exist
        }

        // Remove all StoryTag relationships first
        _db.StoryTags.RemoveRange(tag.StoryTags);

        // Remove the tag
        _db.Tags.Remove(tag);
        _db.SaveChanges();
        return true;
    }

    public IList<Tag> GetAllTags()
    {
        return _db.Tags.OrderBy(t => t.Name).ToList();
    }

    public IList<Story> GetStoriesByTag(int tagId)
    {
        return _db
            .StoryTags.Where(st => st.TagId == tagId)
            .Include(st => st.Story)
            .ThenInclude(s => s.Creator)
            .Include(st => st.Story)
            .ThenInclude(s => s.Subject)
            .Select(st => st.Story)
            .OrderByDescending(s => s.CreatedAt)
            .ToList();
    }

    public bool AddTagToStory(int storyId, int tagId)
    {
        // Check if story exists
        var story = _db.Stories.FirstOrDefault(s => s.Id == storyId);
        if (story == null)
        {
            return false; // Story doesn't exist
        }

        // Check if tag exists
        var tag = _db.Tags.FirstOrDefault(t => t.Id == tagId);
        if (tag == null)
        {
            return false; // Tag doesn't exist
        }

        // Check if the link already exists
        var existingLink = _db.StoryTags.FirstOrDefault(st =>
            st.StoryId == storyId && st.TagId == tagId
        );
        if (existingLink != null)
        {
            return false; // Already tagged
        }

        // Create the link
        var storyTag = new StoryTag { StoryId = storyId, TagId = tagId };

        _db.StoryTags.Add(storyTag);
        _db.SaveChanges();
        return true;
    }

    public bool RemoveTagFromStory(int storyId, int tagId)
    {
        var storyTag = _db.StoryTags.FirstOrDefault(st =>
            st.StoryId == storyId && st.TagId == tagId
        );
        if (storyTag == null)
        {
            return false; // Link doesn't exist
        }

        _db.StoryTags.Remove(storyTag);
        _db.SaveChanges();
        return true;
    }

    public IList<Tag> GetTagsForStory(int storyId)
    {
        return _db
            .StoryTags.Where(st => st.StoryId == storyId)
            .Include(st => st.Tag)
            .Select(st => st.Tag)
            .OrderBy(t => t.Name)
            .ToList();
    }
}
