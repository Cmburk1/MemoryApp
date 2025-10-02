using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Data.Entities;

[Index(nameof(StoryId), nameof(TagId), IsUnique = true)]
public class StoryTag
{
    public int Id { get; set; }

    // Foreign key properties
    public int StoryId { get; set; }
    public int TagId { get; set; }

    // Navigation properties
    [ForeignKey("StoryId")]
    public Story Story { get; set; }

    [ForeignKey("TagId")]
    public Tag Tag { get; set; }
}
