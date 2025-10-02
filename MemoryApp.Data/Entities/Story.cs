using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MemoryApp.Data.Entities;

public class Story
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; }

    [Required]
    public string Body { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? EventDate { get; set; }

    // Foreign key properties
    public int CreatorId { get; set; }
    public int SubjectId { get; set; }

    public List<Media> MediaFiles { get; set; } = new();

    // Navigation properties
    [ForeignKey("CreatorId")]
    [InverseProperty("StoriesCreated")]
    public User Creator { get; set; }

    [ForeignKey("SubjectId")]
    [InverseProperty("StoriesWhereSubject")]
    public SubjectProfile Subject { get; set; }

    // Tags for this story
    public ICollection<StoryTag> StoryTags { get; set; } = new List<StoryTag>();

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
