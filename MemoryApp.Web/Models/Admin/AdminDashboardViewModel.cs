using MemoryApp.Web.Models.Admin;

public class AdminDashboardViewModel
{
    public int UserCount { get; set; }
    public int SubjectCount { get; set; }
    public List<AdminSubjectOverviewViewModel> Subjects { get; set; }
}
