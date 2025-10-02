using System;
using MemoryApp.Data.Entities;

namespace MemoryApp.Web.Models.Subject
{
    public class CreateSubjectViewModel
    {
        // Basic User Info
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }

        // Subject Info
        public DateTime DateOfBirth { get; set; }
        public MaritalStatus MaritalStatus { get; set; }
        public string Description { get; set; }
        public string Diagnosis { get; set; }
        public IFormFile Photo { get; set; }
        public string ExistingImageUrl { get; set; }
    }
}
