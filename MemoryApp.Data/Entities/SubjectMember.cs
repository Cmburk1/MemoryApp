using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Data.Entities;

[Index(nameof(MemberId), nameof(SubjectId), nameof(Role), IsUnique = true)]
public class SubjectMember
{
    public int Id { get; set; }

    public SubjectRole Role { get; set; }

    // Foreign key properties
    public int MemberId { get; set; }
    public int SubjectId { get; set; }

    public DateTime DateEnrolled { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("MemberId")]
    [InverseProperty("SubjectMemberships")]
    public User Member { get; set; }

    [ForeignKey("SubjectId")]
    [InverseProperty("Members")]
    public SubjectProfile Subject { get; set; }
}
