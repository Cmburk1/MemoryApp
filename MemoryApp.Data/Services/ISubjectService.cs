using MemoryApp.Data.Entities;

namespace MemoryApp.Data.Services;

public interface ISubjectService
{
    SubjectProfile CreateSubject(
        SubjectProfile profile,
        int creatorUserId,
        string email,
        string passwordHash
    );

    SubjectProfile GetSubject(int subjectId);

    Paged<SubjectProfile> GetSubjects(int userId, int page = 1, int size = 10);

    SubjectProfile GetSubjectDetails(int id);

    bool IsCreator(int subjectId, int userId);

    bool IsMember(int subjectId, int userId);

    SubjectMember GetSubjectMember(int subjectId, int memberId, bool includeUser = false);

    IEnumerable<SubjectMember> GetSubjectMembers(
        int subjectId,
        SubjectRole? role = null,
        bool includeUsers = false
    );
    
    // List of subjects on the system for admin oversight
    IEnumerable<SubjectMember> GetAllSubjects(bool includeUsers = true);

    // Delete a subject and all its members
    bool DeleteSubject(int id);

    // Remove a member from a subject
    bool RemoveMemberFromSubject(int subjectId, int userId);

    // Update a member's role in a subject
    bool UpdateMemberRole(int subjectId, int userId, SubjectRole newRole);

    // Optionally, get all members for a subject
    IEnumerable<SubjectMember> GetMembers(int subjectId);


    SubjectInvite CreateInvite(int subjectId, int invitedByUserId, string email);
    SubjectInvite GetInviteByToken(string token);
    bool AcceptInvite(string token, int userId);
    IEnumerable<SubjectInvite> GetInvitesForSubject(int subjectId);
}
