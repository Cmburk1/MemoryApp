using System.Collections.Generic;
using MemoryApp.Data.Entities;

namespace MemoryApp.Data.Services
{
    public interface IStoryService
    {
        Story GetStoryById(int id);
        Paged<Story> GetStoriesForUser(int userId, int page = 1, int size = 10);
        Paged<Story> GetStories(int page = 1, int size = 10);

        // Returns all stories for a given subject
        Paged<Story> GetSubjectStories(int userId, int subjectId, int page = 1, int size = 10);

        // Returns all members for a given subject
        Story AddStory(Story story);

        Story UpdateStory(Story story);

        // Story-Tag relationship management
        Story AddTagToStory(int storyId, int tagId);
        Story RemoveTagFromStory(int storyId, int tagId);
        Paged<Story> GetStoriesForUserSubjects(int userId, int page = 1, int size = 10);

        Comment AddComment(int storyId, int userId, string body);
        bool UpdateComment(int commentId, int userId, string body);
        bool DeleteComment(int commentId, int userId);
        int? GetStoryIdForComment(int commentId);
    }
}
