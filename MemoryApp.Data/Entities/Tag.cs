namespace MemoryApp.Data.Entities;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; }

    // Stories tagged with this tag
    public ICollection<StoryTag> StoryTags { get; set; } = new List<StoryTag>();
}
