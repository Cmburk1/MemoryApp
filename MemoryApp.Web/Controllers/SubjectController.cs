using System.Security.Claims;
using MemoryApp.Data.Entities;
using MemoryApp.Data.Extensions;
using MemoryApp.Data.Repositories;
using MemoryApp.Data.Security;
using MemoryApp.Data.Services;
using MemoryApp.Web.Models;
using MemoryApp.Web.Models.Subject;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MemoryApp.Web.Controllers;

[Authorize]
public class SubjectController : BaseController
{
    private readonly ISubjectService _subjectService;
    private readonly IStoryService _storyService;
    private readonly IUserService _userService;
    private readonly DatabaseContext _context;
    private readonly IMailService _mailer;

    public SubjectController(
        IStoryService storyService,
        ISubjectService subjectService,
        IUserService userService,
        IMailService mailer,
        DatabaseContext context
    )
    {
        _storyService = storyService;
        _subjectService = subjectService;
        _userService = userService;
        _mailer = mailer;
        _context = context;
    }

    // GET: /Subject
    public IActionResult Index()
    {
        var userId = int.Parse(User.GetUserId());
        var subjects = _subjectService.GetSubjects(userId);
        return View(subjects);
    }

    // GET: /Subject/Details/{id}
    public IActionResult Details(int id)
    {
        var subject = _subjectService.GetSubjectDetails(id);
        if (subject == null)
            return NotFound();

        var currentUserId = int.Parse(User.GetUserId());
        var viewModel = new SubjectProfileViewModel
        {
            Id = subject.Id,
            SubjectProfile = subject,
            IsCreator = _subjectService.IsCreator(subject.Id, currentUserId),
            IsMember = _subjectService.IsMember(subject.Id, currentUserId),
        };

        return View(viewModel);
    }

    // GET: /Subject/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Subject/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CreateSubjectViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var creatorId = int.Parse(User.GetUserId());

        // Handle photo upload
        string imageUrl = null;
        if (model.Photo != null && model.Photo.Length > 0)
        {
            var uploadsFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "subjects"
            );
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(model.Photo.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                model.Photo.CopyTo(stream);
            }

            imageUrl = $"/uploads/subjects/{fileName}";
        }

        // Build profile object
        var profile = new SubjectProfile
        {
            Name = model.Name,
            DateOfBirth = model.DateOfBirth,
            MaritalStatus = model.MaritalStatus,
            Description = model.Description,
            Diagnosis = model.Diagnosis,
            ImageUrl = imageUrl,
        };

        // Call service
        var subject = _subjectService.CreateSubject(
            profile,
            creatorId,
            model.Email,
            Hasher.CalculateHash(model.Password)
        );

        if (subject == null)
        {
            ModelState.AddModelError(
                "Email",
                "Sorry, this email already exists or is already linked to a subject."
            );
            return View(model);
        }

        Alert("Subject created successfully!", AlertType.success);
        return RedirectToAction(nameof(Index));
    }

    // GET: /Subject/Edit/{id}
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var subject = _context.SubjectProfiles.Include(s => s.User).FirstOrDefault(s => s.Id == id);

        if (subject == null)
            return NotFound();

        var model = new CreateSubjectViewModel
        {
            Name = subject.Name,
            DateOfBirth = subject.DateOfBirth,
            MaritalStatus = subject.MaritalStatus,
            Description = subject.Description,
            Diagnosis = subject.Diagnosis,
            Email = subject.User.Email,
            ExistingImageUrl = subject.ImageUrl,
        };

        return View(model);
    }

    // POST: /Subject/Edit/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, CreateSubjectViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var subject = _context.SubjectProfiles.Include(s => s.User).FirstOrDefault(s => s.Id == id);
        if (subject == null)
            return NotFound();

        subject.Name = model.Name;
        subject.DateOfBirth = model.DateOfBirth;
        subject.MaritalStatus = model.MaritalStatus;
        subject.Description = model.Description;
        subject.Diagnosis = model.Diagnosis;

        // handle new photo upload
        if (model.Photo != null && model.Photo.Length > 0)
        {
            var uploadsFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "subjects"
            );
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(model.Photo.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                model.Photo.CopyTo(stream);
            }

            subject.ImageUrl = $"/uploads/subjects/{fileName}";
        }

        _context.SaveChanges();

        Alert("Subject updated successfully!", AlertType.success);
        return RedirectToAction(nameof(Details), new { id = subject.Id });
    }

    // POST: /Subject/Delete/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var subject = _context
            .SubjectProfiles.Include(sp => sp.Members)
            .FirstOrDefault(sp => sp.Id == id);
        if (subject == null)
            return NotFound();

        // Remove related members first (if needed)
        _context.SubjectMembers.RemoveRange(subject.Members);
        _context.SubjectProfiles.Remove(subject);
        _context.SaveChanges();

        TempData["AlertMessage"] = "Subject deleted successfully!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangeMemberRole(int subjectId, int memberId, SubjectRole newRole)
    {
        var userId = int.Parse(User.GetUserId());

        // Ensure only the creator can do this
        if (!_subjectService.IsCreator(subjectId, userId))
        {
            return Forbid();
        }

        var success = _subjectService.UpdateMemberRole(subjectId, memberId, newRole);

        if (!success)
        {
            TempData["Error"] = "Could not update member role.";
        }

        return RedirectToAction("Details", new { id = subjectId });
    }

    // POST: /Subject/RemoveMember
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveMember(int subjectId, int memberId)
    {
        var currentUserId = int.Parse(User.GetUserId());

        // Verify the current user is the creator
        var isCreator = _context.SubjectMembers.Any(sm =>
            sm.SubjectId == subjectId
            && sm.MemberId == currentUserId
            && sm.Role == SubjectRole.creator
        );

        if (!isCreator)
        {
            Alert("Only the creator can remove members.", AlertType.danger);
            return RedirectToAction("Details", new { id = subjectId });
        }

        // Prevent the creator from removing themselves
        if (memberId == currentUserId)
        {
            Alert("You cannot remove yourself as the creator.", AlertType.warning);
            return RedirectToAction("Details", new { id = subjectId });
        }

        var member = _context.SubjectMembers.FirstOrDefault(sm =>
            sm.SubjectId == subjectId && sm.MemberId == memberId
        );

        if (member == null)
        {
            Alert("Member not found.", AlertType.warning);
            return RedirectToAction("Details", new { id = subjectId });
        }

        _context.SubjectMembers.Remove(member);
        _context.SaveChanges();

        Alert("Member removed successfully.", AlertType.success);
        return RedirectToAction("Details", new { id = subjectId });
    }

    // POST: /Subject/Invite
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Invite(int subjectId, string email)
    {
        var creatorId = int.Parse(User.GetUserId());

        // Check if email belongs to a registered user
        var existingUser = _context.Users.FirstOrDefault(u => u.Email == email);

        // Create the invite regardless of registration status
        var invite = _subjectService.CreateInvite(subjectId, creatorId, email);

        if (invite == null)
        {
            Alert(
                "Could not create invite. Only the creator can invite, or invite already exists.",
                AlertType.warning
            );
            return RedirectToAction("Details", new { id = subjectId });
        }

        // Generate link to JoinInvite action
        var link = Url.Action(
            "JoinInvite",
            "Subject",
            new { token = invite.Token },
            Request.Scheme
        );

        var body =
            existingUser != null
                ? $"You have been invited to join subject {invite.SubjectId}. Click <a href='{link}'>here</a> to accept."
                : $"You have been invited to join subject {invite.SubjectId}. You need to register first. Click <a href='{link}'>here</a> to register and accept the invite.";

        var success = _mailer.SendMail("You're invited!", body, email);

        if (!success)
        {
            Alert(
                "Failed to send invite email. Please check your email settings.",
                AlertType.danger
            );
        }
        else
        {
            if (existingUser == null)
                Alert(
                    "Invite sent. The user is not registered yet and will need to register first.",
                    AlertType.info
                );
            else
                Alert("Invite sent successfully.", AlertType.success);
        }

        return RedirectToAction("Details", new { id = subjectId });
    }

    // GET: /Subject/AcceptInvite?token={token}
    [HttpGet]
    public IActionResult AcceptInvite(string token)
    {
        if (!User.Identity.IsAuthenticated)
        {
            // Redirect to login/register with returnUrl
            return RedirectToAction(
                "Login",
                "Account",
                new { returnUrl = Url.Action("AcceptInvite", "Subject", new { token }) }
            );
        }

        // User is logged in, show confirmation page
        var invite = _context
            .SubjectInvites.Include(i => i.Subject)
            .ThenInclude(s => s.User)
            .Include(i => i.InvitedByUser)
            .FirstOrDefault(i => i.Token == token && i.AcceptedAt == null);

        if (invite == null)
        {
            TempData["AlertMessage"] = "Invalid or expired invite token.";
            TempData["AlertType"] = "danger";
            return RedirectToAction("PendingInvites");
        }

        // Show confirmation page
        return View(invite); // Create AcceptInvite.cshtml view
    }

    // POST: /Subject/AcceptInvite
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AcceptInviteConfirmed(string token)
    {
        if (!User.Identity.IsAuthenticated)
        {
            return RedirectToAction(
                "Login",
                "Account",
                new { returnUrl = Url.Action("AcceptInvite", "Subject", new { token }) }
            );
        }

        var userId = int.Parse(User.GetUserId());

        var invite = _context
            .SubjectInvites.Include(i => i.Subject)
            .FirstOrDefault(i => i.Token == token && i.AcceptedAt == null);

        if (invite == null)
        {
            TempData["AlertMessage"] = "Invalid or expired invite token.";
            TempData["AlertType"] = "danger";
            return RedirectToAction("PendingInvites");
        }

        // Add user as member if not already
        if (
            !_context.SubjectMembers.Any(sm =>
                sm.SubjectId == invite.SubjectId && sm.MemberId == userId
            )
        )
        {
            _context.SubjectMembers.Add(
                new SubjectMember
                {
                    SubjectId = invite.SubjectId,
                    MemberId = userId,
                    Role = SubjectRole.member,
                    DateEnrolled = DateTime.UtcNow,
                }
            );
        }

        invite.AcceptedAt = DateTime.UtcNow;
        _context.SaveChanges();

        TempData["AlertMessage"] = $"You joined subject {invite.Subject.Name}!";
        TempData["AlertType"] = "success";

        return RedirectToAction("Details", "Subject", new { id = invite.SubjectId });
    }

    // GET: /Subject/JoinInvite?token={token}
    [HttpGet]
    public IActionResult JoinInvite(string token)
    {
        if (!User.Identity.IsAuthenticated)
        {
            // Redirect to login (or register) with returnUrl pointing to AcceptInvite
            var returnUrl = Url.Action("PendingInvites", "Subject");
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        // Already logged in, redirect to AcceptInvite to confirm the invite
        return RedirectToAction("PendingInvites", "Subject");
    }

    // GET: /Subject/PendingInvites
    public IActionResult PendingInvites()
    {
        var userEmail = User.FindFirstValue(ClaimTypes.Email);

        Console.WriteLine("Logged in user email: " + userEmail);

        var invites = _context
            .SubjectInvites.Include(i => i.Subject)
            .ThenInclude(s => s.User)
            .Include(i => i.InvitedByUser)
            .Where(i => i.Email == userEmail && i.AcceptedAt == null && i.DeclinedAt == null)
            .ToList();

        return View(invites);
    }

    // GET: /Subject/Join
    [HttpGet]
    public IActionResult Join(string token)
    {
        if (!User.Identity.IsAuthenticated)
        {
            // User not logged in, redirect to Login with returnUrl
            return RedirectToAction(
                "Login",
                "Account",
                new { returnUrl = Url.Action("Join", "Subject", new { token }) }
            );
        }

        // User is logged in, show confirmation page or directly process the join
        return View(model: token);
    }

    // POST: /Subject/Join
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult JoinConfirmed(string token)
    {
        if (!User.Identity.IsAuthenticated)
        {
            // Redirect to login page and preserve the token in the returnUrl
            return RedirectToAction(
                "Login",
                "Account",
                new { returnUrl = Url.Action("Join", "Subject", new { token }) }
            );
        }

        var userId = int.Parse(User.GetUserId());

        // Check if invite exists
        var invite = _context
            .SubjectInvites.Include(i => i.Subject)
            .FirstOrDefault(i => i.Token == token && i.AcceptedAt == null);

        if (invite == null)
        {
            Alert("Invalid or expired invite token.", AlertType.danger);
            return RedirectToAction("Index", "Home");
        }

        // Check if user is already a member
        if (
            _context.SubjectMembers.Any(sm =>
                sm.SubjectId == invite.SubjectId && sm.MemberId == userId
            )
        )
        {
            TempData["AlertMessage"] = "You are already a member of this subject.";
            TempData["AlertType"] = "warning";
            return RedirectToAction("Details", "Subject", new { id = invite.SubjectId });
        }

        // Add user as member
        var subjectMember = new SubjectMember
        {
            MemberId = userId,
            SubjectId = invite.SubjectId,
            Role = SubjectRole.member,
            DateEnrolled = DateTime.UtcNow,
        };
        _context.SubjectMembers.Add(subjectMember);

        // Mark invite as accepted
        invite.AcceptedAt = DateTime.UtcNow;
        _context.SaveChanges();

        TempData["AlertMessage"] = $"You have successfully joined subject {invite.Subject.Name}.";
        TempData["AlertType"] = "success";

        return RedirectToAction("Details", "Subject", new { id = invite.SubjectId });
    }

    // POST: /Subject/DeclineInviteConfirmed
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeclineInviteConfirmed(string token)
    {
        var userId = int.Parse(User.GetUserId());
        var invite = _context
            .SubjectInvites.Include(i => i.Subject)
            .FirstOrDefault(i => i.Token == token && i.AcceptedAt == null && i.DeclinedAt == null);

        if (invite != null)
        {
            invite.DeclinedAt = DateTime.UtcNow;
            _context.SaveChanges();

            TempData["AlertMessage"] =
                $"You have declined the invitation to join '{invite.Subject.Name}'.";
            TempData["AlertType"] = "info";
        }

        return RedirectToAction("Index", "Home"); // send user to home page
    }
}
