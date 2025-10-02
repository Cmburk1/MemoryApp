using System;
using System.Diagnostics;
using System.Linq;
using MemoryApp.Data.Entities;
using MemoryApp.Data.Extensions;
using MemoryApp.Data.Repositories;
using MemoryApp.Web.Models;
using MemoryApp.Web.Models.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MemoryApp.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly DatabaseContext _db;

        public HomeController(ILogger<HomeController> logger, DatabaseContext context)
        {
            _logger = logger;
            _db = context;
        }

        public IActionResult Index()
        {
            var userId = User.Identity.IsAuthenticated ? int.Parse(User.GetUserId()) : 0;

            // Only load counts if the user is admin
            if (User.IsInRole("admin"))
            {
                ViewBag.UserCount = _db.Users.Count();
                ViewBag.SubjectCount = _db.SubjectProfiles.Count();
                ViewBag.StoryCount = _db.Stories.Count();
            }

            // Load pending invites for logged-in user
            List<SubjectInvite> pendingInvites = new List<SubjectInvite>();
            if (userId > 0)
            {
                pendingInvites = _db
                    .SubjectInvites.Include(i => i.Subject)
                    .Include(i => i.InvitedByUser)
                    .Where(i => i.Email == User.Identity.Name && i.AcceptedAt == null)
                    .ToList();
            }

            var model = new HomeViewModel { PendingInvites = pendingInvites };

            return View(model);
        }

        [Authorize]
        public IActionResult Secure()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult About()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(
                new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                }
            );
        }
    }
}
