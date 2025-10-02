namespace MemoryApp.Web.Models.Subject
{
    public class InviteConfirmationViewModel
    {
        public int SubjectId { get; set; }
        public string Token { get; set; }
        public string InviteUrl { get; set; }
    }
}
