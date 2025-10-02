using MemoryApp.Data.Entities;

public class Media
{
    public int Id { get; set; }

    public string FilePath { get; set; }

    public string MediaType { get; set; } //  image/jpeg, video/mp4
    public int UploadedBy { get; set; }
    public DateTime UploadDate { get; set; } = DateTime.UtcNow;

    // Optional: link back to story
    public int StoryId { get; set; }
    public Story Story { get; set; }
}
