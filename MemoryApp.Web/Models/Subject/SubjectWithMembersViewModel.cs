using System.Collections.Generic;
using MemoryApp.Data.Entities;

namespace MemoryApp.Web.Models.Subject
{
    public class SubjectWithMembersViewModel
    {
        public User SubjectUser { get; set; }
        public User Creator { get; set; }
        public List<User> Members { get; set; }
        public List<User> Guests { get; set; }

        public SubjectWithMembersViewModel()
        {
            Members = new List<User>();
            Guests = new List<User>();
        }
    }
}
