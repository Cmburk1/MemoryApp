using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using MemoryApp.Data.Security;
using MemoryApp.Data.Services;
using Microsoft.Extensions.Logging;

namespace MemoryApp.Data.Services;

public class UserServiceDb : IUserService
{
    private readonly DatabaseContext ctx;

    public UserServiceDb(DatabaseContext ctx)
    {
        this.ctx = ctx;
    }

    public void Initialise()
    {
        ctx.Initialise();
    }

    // ------------------ User Related Operations ------------------------

    // retrieve list of Users
    public IList<User> GetUsers()
    {
        return ctx.Users.ToList();
    }

    // retrieve paged list of users
    public Paged<User> GetUsers(
        int page = 1,
        int size = 10,
        string orderBy = "id",
        string direction = "asc"
    )
    {
        var query = (orderBy.ToLower(), direction.ToLower()) switch
        {
            ("id", "asc") => ctx.Users.OrderBy(r => r.Id),
            ("id", "desc") => ctx.Users.OrderByDescending(r => r.Id),
            ("name", "asc") => ctx.Users.OrderBy(r => r.Name),
            ("name", "desc") => ctx.Users.OrderByDescending(r => r.Name),
            ("email", "asc") => ctx.Users.OrderBy(r => r.Email),
            ("email", "desc") => ctx.Users.OrderByDescending(r => r.Email),
            _ => ctx.Users.OrderBy(r => r.Id),
        };

        return query.ToPaged(page, size, orderBy, direction);
    }

    // Retrive User by Id
    public User GetUser(int id)
    {
        return ctx.Users.FirstOrDefault(s => s.Id == id);
    }

    // Add a new User checking a User with same email does not exist
    public User AddUser(string name, string email, string password, UserRole role)
    {
        var user = new User
        {
            Name = name,
            Email = email,
            Password = password, // don't hash yet - let AddUser(User) handle it
            Role = role,
        };
        return AddUser(user);
    }

    // Add a new User checking a User with same email does not exist
    public User AddUser(User user)
    {
        var existing = GetUserByEmail(user.Email);
        if (existing != null)
        {
            return null;
        }

        // Hash the password if it's not already hashed
        user.Password = Hasher.CalculateHash(user.Password);
        ctx.Users.Add(user);
        ctx.SaveChanges();
        return user; // return newly added User
    }

    // Delete the User identified by Id returning true if deleted and false if not found
    public bool DeleteUser(int id)
    {
        var user = GetUser(id);
        if (user == null)
            return false;

        // Transfer or delete owned subjects
        var ownedSubjects = ctx.SubjectProfiles.Where(sp => sp.UserId == user.Id).ToList();

        foreach (var subject in ownedSubjects)
        {
            var nextOwnerMembership = ctx
                .SubjectMembers.Where(sm => sm.SubjectId == subject.Id && sm.MemberId != user.Id)
                .OrderBy(sm => sm.Id)
                .FirstOrDefault();

            if (nextOwnerMembership != null)
            {
                subject.UserId = nextOwnerMembership.MemberId;
                nextOwnerMembership.Role = SubjectRole.creator;
            }
            else
            {
                // no members left, delete subject (cascade deletes stories, comments, tags, etc.)
                ctx.SubjectProfiles.Remove(subject);
            }
        }

        // Reassign or clean up stories created by this user
        var userStories = ctx.Stories.Where(s => s.CreatorId == user.Id).ToList();
        foreach (var story in userStories)
        {
            var subjectOwner = ctx
                .SubjectProfiles.Where(sp => sp.Id == story.SubjectId)
                .Select(sp => sp.UserId)
                .FirstOrDefault();

            if (subjectOwner != 0 && subjectOwner != user.Id)
            {
                // reassign story to subject owner
                story.CreatorId = subjectOwner;
            }
            else
            {
                // if subject is being deleted anyway, let cascade handle it
                // otherwise, delete story directly
                ctx.Stories.Remove(story);
            }
        }

        //  Delete comments by this user
        var comments = ctx.Comments.Where(c => c.UserId == user.Id).ToList();
        ctx.Comments.RemoveRange(comments);

        // Remove user from memberships
        var memberships = ctx.SubjectMembers.Where(sm => sm.MemberId == user.Id).ToList();
        ctx.SubjectMembers.RemoveRange(memberships);

        // Finally delete the user
        ctx.Users.Remove(user);

        ctx.SaveChanges();
        return true;
    }

    // Update the User with the details in updated
    public User UpdateUser(User updated)
    {
        // verify the User exists
        var User = GetUser(updated.Id);
        if (User == null)
        {
            return null;
        }
        // verify email address is registered or available to this user
        if (!IsEmailAvailable(updated.Email, updated.Id))
        {
            return null;
        }
        // update the details of the User retrieved and save
        User.Name = updated.Name;
        User.Email = updated.Email;
        User.Password = Hasher.CalculateHash(updated.Password);
        User.Role = updated.Role;

        ctx.SaveChanges();
        return User;
    }

    // Find a user with specified email address
    public User GetUserByEmail(string email)
    {
        return ctx.Users.FirstOrDefault(u => u.Email == email);
    }

    // Verify if email is available or registered to specified user
    public bool IsEmailAvailable(string email, int userId)
    {
        return ctx.Users.FirstOrDefault(u => u.Email == email && u.Id != userId) == null;
    }

    public IList<User> GetUsersQuery(Func<User, bool> q)
    {
        return ctx.Users.Where(q).ToList();
    }

    public User Authenticate(string email, string password)
    {
        // retrieve the user based on the EmailAddress (assumes EmailAddress is unique)
        var user = GetUserByEmail(email);

        // Verify the user exists and Hashed User password matches the password provided
        return (user != null && Hasher.ValidateHash(user.Password, password)) ? user : null;
        //return (user != null && user.Password == password ) ? user: null;
    }

    public string ForgotPassword(string email)
    {
        var user = ctx.Users.FirstOrDefault(u => u.Email == email);
        if (user != null)
        {
            // invalidate any previous tokens
            ctx.ForgotPasswords.Where(t => t.Email == email && t.ExpiresAt > DateTime.Now)
                .ToList()
                .ForEach(t => t.ExpiresAt = DateTime.MinValue);
            var f = new ForgotPassword { Email = email, Token = Guid.NewGuid().ToString() };
            ctx.ForgotPasswords.Add(f);
            ctx.SaveChanges();
            return f.Token;
        }
        return null;
    }

    public User ResetPassword(string email, string token, string password)
    {
        // find user by email
        var user = ctx.Users.FirstOrDefault(u => u.Email == email);
        if (user == null)
        {
            return null; // user not found
        }
        // find valid reset token for user
        var reset = ctx.ForgotPasswords.FirstOrDefault(t =>
            t.Email == email && t.Token == token && t.ExpiresAt > DateTime.Now
        );
        if (reset == null)
        {
            return null; // reset token invalid
        }

        // valid token and user so update password, invalidate the token and return the user
        reset.ExpiresAt = DateTime.MinValue;
        user.Password = Hasher.CalculateHash(password);
        ctx.SaveChanges();
        return user;
    }

    public IList<string> GetValidPasswordResetTokens()
    {
        // return non expired tokens
        return ctx
            .ForgotPasswords.Where(t => t.ExpiresAt > DateTime.Now)
            .Select(t => t.Token)
            .ToList();
    }

    public IList<User> GetSubjectUsers()
    {
        return ctx.Users.Where(u => ctx.SubjectMembers.Any(sm => sm.SubjectId == u.Id)).ToList();
    }

    public IList<User> GetAllUsers()
    {
        return ctx.Users.ToList();
    }
}
