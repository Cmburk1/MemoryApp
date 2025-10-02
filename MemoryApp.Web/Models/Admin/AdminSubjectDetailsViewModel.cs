using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using MemoryApp.Data.Entities;

namespace MemoryApp.Web.Models.Admin
{
    public class AdminSubjectDetailsViewModel
    {
        public int SubjectUserId { get; set; }
        public string SubjectName { get; set; }
        public List<User> Members { get; set; } = new();
        public List<User> Guests { get; set; } = new();
    }
}
