using MemoryApp.Data.Entities;
using MemoryApp.Data.Extensions;
using MemoryApp.Data.Repositories;
using MemoryApp.Data.Services;
using MemoryApp.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Web.Controllers;

public class StoryController : Controller
{
    private readonly IStoryService _storyService;
    private readonly ITagService _tagService;
    private readonly DatabaseContext _context;

    public StoryController(
        IStoryService storyService,
        ITagService tagService,
        DatabaseContext context
    )
    {
        _storyService = storyService;
        _tagService = tagService;
        _context = context;
    }

    // GET: /Story
    [HttpGet]
    public IActionResult Index(int page = 1, int size = 10)
    {
        var userIdString = User.GetUserId();
        if (string.IsNullOrEmpty(userIdString))
            return RedirectToAction("Login", "User");

        var userId = int.Parse(userIdString);

        var stories = _storyService.GetStoriesForUser(userId, page, size);
        return View(stories);
    }

    // GET: /Story/Subject/5
    [HttpGet("Story/Subject/{subjectId}")]
    public IActionResult ListBySubject(int subjectId, int page = 1)
    {
        var userId = int.Parse(User.GetUserId());

        var stories = _storyService.GetSubjectStories(userId, subjectId);
        ViewBag.SubjectId = subjectId;
        return View(stories);
    }

    // GET: /Story/Details/5
    [HttpGet("Story/Details/{id}")]
    public IActionResult Details(int id)
    {
        // You may want to add a GetStoryById method to IStoryService for full details
        var story = _storyService.GetStoryById(id);
        if (story == null)
            return NotFound();

        // Get tags for this story
        var tags = _tagService.GetTagsForStory(id);
        ViewBag.Tags = tags;

        return View(story);
    }

    // GET: /Story/Create
    [HttpGet]
    public IActionResult Create(int subjectId, DateTime? eventDate)
    {
        var userIdStr = User.GetUserId();
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
        {
            // Not logged in  redirect them
            return RedirectToAction("Login", "Account");
        }

        var story = new Story
        {
            SubjectId = subjectId,
            CreatorId = userId,
            EventDate = eventDate ?? DateTime.UtcNow, // default to now, user can change
        };

        // Get all tags to show in a multi-select list
        ViewBag.AllTags = _tagService.GetAllTags();

        return View(story);
    }

    // POST: /Story/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Story model, int[] selectedTagIds, List<IFormFile> mediaFiles)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AllTags = _tagService.GetAllTags();
            return View(model);
        }

        // verify that model.CreatorId matches logged in user
        var loggedInUserId = int.Parse(User.GetUserId());
        if (model.CreatorId != loggedInUserId)
        {
            ModelState.AddModelError("", "Creator ID mismatch.");
            ViewBag.AllTags = _tagService.GetAllTags();
            return View(model);
        }

        // Handle uploaded media files
        if (mediaFiles != null && mediaFiles.Count > 0)
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadsFolder);

            model.MediaFiles = new List<Media>();

            foreach (var file in mediaFiles)
            {
                if (file.Length > 0)
                {
                    // Limit to 200 MB
                    if (file.Length > 200 * 1024 * 1024)
                    {
                        ModelState.AddModelError(
                            "",
                            $"File {file.FileName} is too large. Max 200 MB allowed."
                        );
                        ViewBag.AllTags = _tagService.GetAllTags();
                        return View(model);
                    }

                    // only allow images and videos
                    if (
                        !file.ContentType.StartsWith("image")
                        && !file.ContentType.StartsWith("video")
                    )
                    {
                        ModelState.AddModelError("", $"File {file.FileName} has unsupported type.");
                        ViewBag.AllTags = _tagService.GetAllTags();
                        return View(model);
                    }
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        file.CopyTo(stream); // synchronous
                    }

                    var media = new Media
                    {
                        FilePath = "/uploads/" + fileName,
                        MediaType = file.ContentType,
                        UploadedBy = loggedInUserId,
                        UploadDate = DateTime.UtcNow,
                        Story = model,
                    };
                    model.MediaFiles.Add(media);
                }
            }
        }

        var createdStory = _storyService.AddStory(model);
        if (createdStory == null)
        {
            ModelState.AddModelError("", "Failed to add story. Check permissions.");
            ViewBag.AllTags = _tagService.GetAllTags();
            return View(model);
        }

        // Assign selected tags to the newly created story
        if (selectedTagIds != null && selectedTagIds.Length > 0)
        {
            foreach (var tagId in selectedTagIds)
            {
                _tagService.AddTagToStory(createdStory.Id, tagId);
            }
        }

        return RedirectToAction("Details", "Subject", new { id = model.SubjectId });
    }

    // GET: /Story/Edit/5
    [HttpGet("Story/Edit/{id}")]
    public IActionResult Edit(int id)
    {
        var story = _storyService.GetStoryById(id);
        if (story == null)
            return NotFound();

        ViewBag.AllTags = _tagService.GetAllTags();
        return View(story);
    }

    // POST: /Story/Edit/5
    [HttpPost("Story/Edit/{id}")]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Story model, List<IFormFile> mediaFiles, int[] selectedTagIds)
    {
        var story = _storyService.GetStoryById(id);
        if (story == null)
            return NotFound();

        // Update title and body
        story.Title = model.Title;
        story.Body = model.Body;
        story.EventDate = model.EventDate;

        var userId = int.Parse(User.GetUserId());

        // Handle media uploads
        if (mediaFiles != null && mediaFiles.Count > 0)
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadsFolder);

            foreach (var file in mediaFiles)
            {
                if (file.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using var stream = new FileStream(filePath, FileMode.Create);
                    file.CopyTo(stream);

                    story.MediaFiles.Add(
                        new Media
                        {
                            FilePath = "/uploads/" + fileName,
                            MediaType = file.ContentType,
                            UploadedBy = userId,
                            UploadDate = DateTime.UtcNow,
                        }
                    );
                }
            }
        }

        // Update tags
        if (selectedTagIds != null)
        {
            // Optional: Remove tags not in selectedTagIds first
            var currentTagIds = story.StoryTags.Select(st => st.TagId).ToList();
            foreach (var tagId in currentTagIds.Except(selectedTagIds))
            {
                _tagService.RemoveTagFromStory(story.Id, tagId);
            }
            foreach (var tagId in selectedTagIds.Except(currentTagIds))
            {
                _tagService.AddTagToStory(story.Id, tagId);
            }
        }

        _storyService.UpdateStory(story);

        return RedirectToAction("Details", new { id = story.Id });
    }

    // POST: /Story/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var story = _context.Stories.FirstOrDefault(s => s.Id == id);

        if (story == null)
            return NotFound();

        var currentUserId = int.Parse(User.GetUserId());

        // Only allow creator to delete
        if (story.CreatorId != currentUserId)
            return Forbid();

        var subjectId = story.SubjectId;

        _context.Stories.Remove(story);
        _context.SaveChanges();

        TempData["AlertMessage"] = "Story deleted successfully.";
        TempData["AlertType"] = "success";

        return RedirectToAction("Details", "Subject", new { id = subjectId });
    }

    // GET: /Story/MySubjects
    [HttpGet("Story/MySubjects")]
    public IActionResult MySubjects()
    {
        var userIdString = User.GetUserId();
        if (string.IsNullOrEmpty(userIdString))
        {
            TempData["Error"] = "You must be logged in to view your subjects' stories.";
            return RedirectToAction("Index");
        }
        var userId = int.Parse(userIdString);

        var stories = _storyService.GetStoriesForUserSubjects(userId);

        return View("Index", stories);
    }

    // GET: /Story/ForSubject/5
    [HttpGet("Story/ForSubject/{subjectId}")]
    public IActionResult ForSubject(int subjectId, int page = 1)
    {
        var storiesPaged = _storyService.GetSubjectStories(subjectId, page);

        // Pass SubjectId to view for the back button
        ViewBag.SubjectId = subjectId;

        return View("ListBySubject", storiesPaged);
    }

    // Return JSON events for a subject's calendar
    [HttpGet]
    public IActionResult GetCalendarEvents(int subjectId)
    {
        var events = _context
            .Stories.Where(s => s.SubjectId == subjectId && s.EventDate != null) // only dated stories
            .Select(s => new
            {
                id = s.Id,
                title = s.Title,
                start = s.EventDate.Value.ToString("yyyy-MM-dd"),
                url = Url.Action("Details", "Story", new { id = s.Id }), // clickable link
            })
            .ToList();

        return Json(events);
    }

    // POST: /Story/AddComment
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddComment(int storyId, string body)
    {
        var userIdString = User.GetUserId();
        if (string.IsNullOrEmpty(userIdString))
        {
            TempData["Error"] = "You must be logged in to comment.";
            return RedirectToAction("Details", new { id = storyId });
        }

        var userId = int.Parse(userIdString);
        var comment = _storyService.AddComment(storyId, userId, body);

        if (comment == null)
        {
            TempData["Error"] = "You do not have permission to comment.";
        }

        return RedirectToAction("Details", new { id = storyId });
    }

    // POST: /Story/UpdateComment
    [HttpPost]
    public IActionResult UpdateComment(int commentId, string body)
    {
        var userId = int.Parse(User.GetUserId());

        var success = _storyService.UpdateComment(commentId, userId, body);

        var storyId = _storyService.GetStoryIdForComment(commentId);

        if (storyId == null)
        {
            return RedirectToAction("Index", "Home"); // fallback if missing
        }

        if (!success)
        {
            TempData["AlertMessage"] = "You are not authorized to update this comment.";
            TempData["AlertType"] = "danger";
        }
        else
        {
            TempData["AlertMessage"] = "Comment updated successfully.";
            TempData["AlertType"] = "success";
        }

        return RedirectToAction("Details", "Story", new { id = storyId });
    }

    // POST: /Story/DeleteComment
    [HttpPost]
    public IActionResult DeleteComment(int commentId, int storyId)
    {
        var userId = int.Parse(User.GetUserId());
        var success = _storyService.DeleteComment(commentId, userId);

        if (!success)
        {
            TempData["AlertMessage"] = "You are not authorized to delete this comment.";
            TempData["AlertType"] = "danger";
        }
        else
        {
            TempData["AlertMessage"] = "Comment deleted successfully.";
            TempData["AlertType"] = "success";
        }

        // Redirect back to the story details page
        return RedirectToAction("Details", "Story", new { id = storyId });
    }

    // POST: /Story/AddTag
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddTag(int storyId, int tagId)
    {
        var success = _tagService.AddTagToStory(storyId, tagId);

        if (!success)
        {
            TempData["Error"] =
                "Could not add tag (maybe it already exists or the IDs are invalid).";
        }

        return RedirectToAction("Details", new { id = storyId });
    }

    // POST: /Story/RemoveTag
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveTag(int storyId, int tagId)
    {
        var success = _tagService.RemoveTagFromStory(storyId, tagId);

        if (!success)
        {
            TempData["Error"] = "Could not remove tag.";
        }

        return RedirectToAction("Details", new { id = storyId });
    }

    // GET: /Story/Tag/5
    [HttpGet("Story/Tag/{tagId}")]
    public IActionResult ListByTag(int tagId)
    {
        var stories = _tagService.GetStoriesByTag(tagId);
        ViewBag.TagId = tagId;

        return View("Index", stories);
    }
}
