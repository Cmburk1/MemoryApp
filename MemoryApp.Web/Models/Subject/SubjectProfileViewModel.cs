using MemoryApp.Data;
using MemoryApp.Data.Entities;

namespace MemoryApp.Web.Models
{
    public class SubjectProfileViewModel
    {
        public SubjectProfile SubjectProfile { get; set; }

        public int Id { get; set; }
        public bool IsMember { get; set; }
        public bool IsCreator { get; set; }
    }
}
