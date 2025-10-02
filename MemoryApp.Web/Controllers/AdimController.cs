using System.Collections.Generic;
using System.Linq;
using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using MemoryApp.Data.Services;
using MemoryApp.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Web.Controllers
{
    [Authorize(Roles = "admin")]
    public class AdminController : Controller
    {
        private readonly IUserService _userService;
        private readonly ISubjectService _subjectService;
        private readonly DatabaseContext _db;

        public AdminController(
            IUserService userService,
            ISubjectService subjectService,
            DatabaseContext db
        )
        {
            _userService = userService;
            _subjectService = subjectService;
            _db = db;
        }

        // Admin dashboard: list all subjects with member count
        public IActionResult Index()
        {
            // Get all subjects including their members
            var subjects = _db
                .SubjectProfiles.Include(sp => sp.Members)
                .ThenInclude(sm => sm.Member)
                .Include(sp => sp.Invites)
                .ToList();

            var model = subjects
                .Select(sp => new AdminSubjectOverviewViewModel
                {
                    SubjectUserId = sp.Id,
                    SubjectName = sp.Name,
                    MemberCount = sp.Members.Count,
                    InviteCount = sp.Invites?.Count ?? 0,
                    Members = string.Join(
                        ", ",
                        sp.Members.Select(sm => sm.Member?.Name)
                            .Where(n => !string.IsNullOrEmpty(n))
                    ),
                    DateCreated = sp.CreatedAt,
                })
                .ToList();

            ViewBag.UserCount = _db.Users.Count();
            ViewBag.SubjectCount = subjects.Count;

            return View(model);
        }

        // View details of a subject: members, roles, etc.
        public IActionResult SubjectMembers(int subjectId)
        {
            var subject = _subjectService.GetSubject(subjectId);
            if (subject == null)
                return NotFound();

            var members = _subjectService
                .GetSubjectMembers(subjectId, includeUsers: true)
                .Select(sm => new SubjectMemberViewModel
                {
                    UserId = sm.MemberId,
                    UserName = sm.Member?.Name ?? "Unknown",
                    Role = sm.Role.ToString(),
                    DateEnrolled = sm.DateEnrolled,
                })
                .ToList();

            ViewBag.SubjectId = subjectId;
            ViewBag.SubjectName = subject.Name;

            return View(members);
        }

        // View all subjects with member count and details
        public IActionResult ViewSubjects()
        {
            var subjects = _db
                .SubjectProfiles.Include(sp => sp.Members)
                .ThenInclude(sm => sm.Member)
                .ToList();

            var model = subjects
                .Select(sp =>
                {
                    var members = sp
                        .Members.Select(sm => sm.Member?.Name)
                        .Where(n => !string.IsNullOrEmpty(n))
                        .ToList();

                    return new AdminSubjectOverviewViewModel
                    {
                        SubjectUserId = sp.Id,
                        SubjectName = sp.Name,
                        MemberCount = members.Count(),
                        Members = string.Join(", ", members),
                        DateCreated = sp.CreatedAt,
                    };
                })
                .ToList();

            return View(model);
        }

        // Remove a user from a specific subject
        [HttpPost]
        public IActionResult RemoveUserFromSubject(int userId, int subjectId)
        {
            var subject = _subjectService.GetSubject(subjectId);
            if (subject == null)
                return NotFound();

            _subjectService.RemoveMemberFromSubject(subjectId, userId);
            return RedirectToAction("SubjectMembers", new { subjectId });
        }

        // Delete a subject and all its members
        public IActionResult DeleteSubject(int id)
        {
            var subject = _subjectService.GetSubject(id);
            if (subject == null)
                return NotFound();

            foreach (var sm in subject.Members.ToList())
            {
                _subjectService.RemoveMemberFromSubject(sm.SubjectId, sm.MemberId);
            }

            // remove the subject itself
            _db.SubjectProfiles.Remove(subject);
            _db.SaveChanges();

            return RedirectToAction("Index");
        }

        // View all users
        public IActionResult ManageUsers()
        {
            var users = _db
                .Users.Include(u => u.SubjectMemberships)
                .ThenInclude(sm => sm.Subject)
                .ToList()
                .Select(u => new AdminUserViewModel
                {
                    Id = u.Id,
                    Name = u.Name,
                    Email = u.Email,
                    Role = u.Role.ToString(),
                    CreatedAt = u.CreatedAt,
                    Subjects = u
                        .SubjectMemberships.Select(sm => new UserSubjectInfo
                        {
                            SubjectId = sm.SubjectId,
                            SubjectName = sm.Subject.Name,
                            DateEnrolled = sm.DateEnrolled,
                        })
                        .ToList(),
                })
                .ToList();

            return View(users);
        }

        // Delete a user
        public IActionResult DeleteUser(int id)
        {
            var deleted = _userService.DeleteUser(id);
            if (!deleted)
                return NotFound();
            return RedirectToAction("ManageUsers");
        }
    }
}
