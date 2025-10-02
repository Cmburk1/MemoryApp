using System.Collections.Generic;
using MemoryApp.Data.Entities;

namespace MemoryApp.Data.Services
{
    public interface ITagService
    {
        // Tag CRUD operations
        Tag CreateTag(string name);
        bool UpdateTag(int tagId, string newName);
        bool DeleteTag(int tagId);
        IList<Tag> GetAllTags();

        // Tag-based queries
        IList<Story> GetStoriesByTag(int tagId);

        // Story-tag operations
        bool AddTagToStory(int storyId, int tagId);
        bool RemoveTagFromStory(int storyId, int tagId);
        IList<Tag> GetTagsForStory(int storyId);
    }
}
