using System.ComponentModel.DataAnnotations;
using MemoryApp.Data.Entities;
using Microsoft.AspNetCore.Mvc;

namespace MemoryApp.Web.Models;

public class ProfileViewModel
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; }

    [Required]
    [EmailAddress]
    [Remote(action: "VerifyEmailAvailable", controller: "User", AdditionalFields = nameof(Id))]
    public string Email { get; set; }

    public UserRole Role { get; set; }
}
