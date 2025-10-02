using System.ComponentModel.DataAnnotations;

namespace MemoryApp.Web.Models;

public class ForgotPasswordViewModel
{
    [Required]
    public string Email { get; set; }
}
