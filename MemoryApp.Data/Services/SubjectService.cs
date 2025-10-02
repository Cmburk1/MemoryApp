using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace MemoryApp.Data.Services;

public class SubjectService : ISubjectService
{
    private readonly DatabaseContext _db;

    public SubjectService(DatabaseContext db)
    {
        _db = db;
    }

    // Create a new subject profile, along with a linked user account
    public SubjectProfile CreateSubject(
        SubjectProfile profile,
        int creatorId,
        string email,
        string passwordHash
    )
    {
        var creator = _db.Users.Find(creatorId);
        if (creator == null)
            return null;

        // Check if a user already exists with this email
        var existingUser = _db.Users.FirstOrDefault(u => u.Email == email);

        User subjectUser;

        if (existingUser != null)
        {
            // If the user already has a profile, cannot create
            if (_db.SubjectProfiles.Any(sp => sp.UserId == existingUser.Id))
                return null;

            subjectUser = existingUser;
        }
        else
        {
            // Create new user
            subjectUser = new User
            {
                Name = profile.Name,
                Email = email,
                Password = passwordHash ?? Guid.NewGuid().ToString(),
                Role = UserRole.user,
                CreatedAt = DateTime.UtcNow,
            };
            _db.Users.Add(subjectUser);
            _db.SaveChanges();
        }

        // Link user to subject profile
        profile.UserId = subjectUser.Id;
        profile.CreatedAt = DateTime.UtcNow;

        _db.SubjectProfiles.Add(profile);

        // Add memberships
        _db.SubjectMembers.Add(
            new SubjectMember
            {
                Subject = profile,
                MemberId = creatorId,
                Role = SubjectRole.creator,
                DateEnrolled = DateTime.UtcNow,
            }
        );

        _db.SubjectMembers.Add(
            new SubjectMember
            {
                Subject = profile,
                MemberId = subjectUser.Id,
                Role = SubjectRole.subject,
                DateEnrolled = DateTime.UtcNow,
            }
        );

        _db.SaveChanges();

        return profile;
    }
    
    // Get a subject profile by subject ID, including its members
    public SubjectProfile GetSubject(int subjectId)
    {
        return _db
            .SubjectProfiles.Include(sp => sp.Members)
            .ThenInclude(sm => sm.Member)
            .FirstOrDefault(sp => sp.Id == subjectId);
    }

    // Get detailed subject profile including members, invites, and stories
    public SubjectProfile GetSubjectDetails(int id)
    {
        return _db
            .SubjectProfiles.Include(sp => sp.User)
            .Include(sp => sp.Members)
            .ThenInclude(sm => sm.Member)
            .Include(sp => sp.Invites)
            .Include(sp => sp.StoriesWhereSubject)
            .ThenInclude(s => s.Creator)
            .Include(sp => sp.StoriesWhereSubject)
            .ThenInclude(s => s.StoryTags)
            .ThenInclude(st => st.Tag)
            .AsSplitQuery()
            .FirstOrDefault(sp => sp.Id == id);
    }

    // Check if a user is the creator of a subject
    public bool IsCreator(int subjectId, int userId)
    {
        var member = _db
            .SubjectMembers.Where(m =>
                m.SubjectId == subjectId && m.MemberId == userId && m.Role == SubjectRole.creator
            )
            .FirstOrDefault();

        return member != null;
    }
    
    // Check if a user is a member of a subject (either creator or regular member)
    public bool IsMember(int subjectId, int userId)
    {
        var member = _db
            .SubjectMembers.Where(m =>
                m.SubjectId == subjectId && m.MemberId == userId && m.Role == SubjectRole.member
            )
            .FirstOrDefault();

        return member != null;
    }

    // Get all subjects that a user is a member of
    public Paged<SubjectProfile> GetSubjects(int userId, int page = 1, int size = 10)
    {
        return _db
            .SubjectMembers.Where(sm => sm.MemberId == userId)
            .Select(sm => sm.Subject)
            .Distinct()
            .OrderBy(u => u.Id)
            .ToPaged(page, size);
    }
    
    // Update subject profile details
    public bool DeleteSubject(int id)
    {
        var subject = _db
            .SubjectProfiles.Include(sp => sp.Members)
            .FirstOrDefault(sp => sp.Id == id);

        if (subject == null)
            return false;

        _db.SubjectMembers.RemoveRange(subject.Members);
        _db.SubjectProfiles.Remove(subject);
        _db.SaveChanges();
        return true;
    }

    // Get a subject member by subject ID and member ID
    public SubjectMember GetSubjectMember(int subjectId, int memberId, bool includeUser = false)
    {
        var query = _db.SubjectMembers.AsQueryable();
        if (includeUser)
            query = query.Include(sm => sm.Member).Include(sm => sm.Subject);

        return query.FirstOrDefault(sm => sm.SubjectId == subjectId && sm.MemberId == memberId);
    }

    // Get all members of a subject
    public IEnumerable<SubjectMember> GetSubjectMembers(
        int subjectId,
        SubjectRole? role = null,
        bool includeUsers = false
    )
    {
        var query = _db.SubjectMembers.AsQueryable();

        if (includeUsers)
            query = query.Include(sm => sm.Member).Include(sm => sm.Subject);

        query = query.Where(sm => sm.SubjectId == subjectId);

        if (role.HasValue)
            query = query.Where(sm => sm.Role == role.Value);

        return query.ToList();
    }

    // helper method for testing
    public IEnumerable<SubjectMember> GetAllSubjects(bool includeUsers = true)
    {
        var query = _db.SubjectMembers.Where(sm => sm.Role == SubjectRole.subject);

        if (includeUsers)
            query = query.Include(sm => sm.Member);

        return query.ToList();
    }
    
    // Add a member to a subject with a specified role
    public bool RemoveMemberFromSubject(int subjectId, int userId)
    {
        var sm = _db.SubjectMembers.FirstOrDefault(sm =>
            sm.SubjectId == subjectId && sm.MemberId == userId
        );
        if (sm == null)
            return false;

        _db.SubjectMembers.Remove(sm);
        _db.SaveChanges();
        return true;
    }
    
    // Update a member's role within a subject
    public bool UpdateMemberRole(int subjectId, int userId, SubjectRole newRole)
    {
        var sm = _db.SubjectMembers.FirstOrDefault(sm =>
            sm.SubjectId == subjectId && sm.MemberId == userId
        );
        if (sm == null)
            return false;

        sm.Role = newRole;
        _db.SaveChanges();
        return true;
    }

    // Get all members of a subject
    public IEnumerable<SubjectMember> GetMembers(int subjectId)
    {
        return _db
            .SubjectMembers.Where(sm => sm.SubjectId == subjectId)
            .Include(sm => sm.Member)
            .ToList();
    }

    // Create a subject invite
    public SubjectInvite CreateInvite(int subjectId, int invitedByUserId, string email)
    {
        // Ensure only the creator can invite
        var creator = _db.SubjectMembers.FirstOrDefault(sm =>
            sm.SubjectId == subjectId && sm.MemberId == invitedByUserId
        );

        if (creator == null || creator.Role != SubjectRole.creator)
            return null;

        // Avoid duplicate pending invite
        if (
            _db.SubjectInvites.Any(i =>
                i.SubjectId == subjectId && i.Email == email && i.AcceptedAt == null
            )
        )
            return null;

        var invite = new SubjectInvite
        {
            SubjectId = subjectId,
            Email = email,
            Token = Guid.NewGuid().ToString("N"),
            CreatedAt = DateTime.UtcNow,
            InvitedByUserId = invitedByUserId,
        };

        _db.SubjectInvites.Add(invite);
        _db.SaveChanges();

        return invite;
    }
    
    // Get an invite by its token
    public SubjectInvite GetInviteByToken(string token)
    {
        return _db.SubjectInvites.Include(i => i.Subject).FirstOrDefault(i => i.Token == token);
    }

    public bool AcceptInvite(string token, int userId)
    {
        var invite = _db.SubjectInvites.FirstOrDefault(i =>
            i.Token == token && i.AcceptedAt == null
        );
        if (invite == null)
            return false;

        // Add the user as a member of the subject
        if (_db.SubjectMembers.Any(sm => sm.SubjectId == invite.SubjectId && sm.MemberId == userId))
            return false;

        var member = new SubjectMember
        {
            SubjectId = invite.SubjectId,
            MemberId = userId,
            Role = SubjectRole.member,
            DateEnrolled = DateTime.UtcNow,
        };
        _db.SubjectMembers.Add(member);

        invite.AcceptedAt = DateTime.UtcNow;
        _db.SaveChanges();
        return true;
    }
    
    // Get all invites for a subject
    public IEnumerable<SubjectInvite> GetInvitesForSubject(int subjectId)
    {
        return _db.SubjectInvites.Where(i => i.SubjectId == subjectId).ToList();
    }
}
