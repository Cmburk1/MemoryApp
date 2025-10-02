using MemoryApp.Data.Entities;
using MemoryApp.Data.Repositories;
using MemoryApp.Data.Security;

namespace MemoryApp.Data.Services
{
    public static class Seeder
    {
        public static void SeedDb(DatabaseContext db = null)
        {
            db ??= DatabaseContextFactory.CreateContext(provider: "Sqlite");
            db.Initialise();

            // Core users
            var admin = new User
            {
                Id = 999,
                Name = "Admin",
                Email = "admin@mail.com",
                Password = Hasher.CalculateHash("password"),
                Role = UserRole.admin,
            };
            var user1 = new User
            {
                Id = 1,
                Name = "Alice",
                Email = "user1@mail.com",
                Password = Hasher.CalculateHash("password"),
            };
            var user2 = new User
            {
                Id = 2,
                Name = "Bob",
                Email = "user2@mail.com",
                Password = Hasher.CalculateHash("password"),
            };
            var user3 = new User
            {
                Id = 3,
                Name = "Chris",
                Email = "user3@mail.com",
                Password = Hasher.CalculateHash("password"),
            };
            var user4 = new User
            {
                Id = 4,
                Name = "Jane",
                Email = "user4@mail.com",
                Password = Hasher.CalculateHash("password"),
            };
            db.Users.AddRange(admin, user1, user2, user3, user4);
            db.SaveChanges();

            // Subject users
            var jimUser = new User
            {
                Name = "Jim",
                Email = "jim@mail.com",
                Password = Hasher.CalculateHash("password"),
                Role = UserRole.user,
            };
            var maryUser = new User
            {
                Name = "Mary",
                Email = "mary@mail.com",
                Password = Hasher.CalculateHash("password"),
                Role = UserRole.user,
            };
            var samUser = new User
            {
                Name = "Sam",
                Email = "sam@mail.com",
                Password = Hasher.CalculateHash("password"),
                Role = UserRole.user,
            };
            db.Users.AddRange(jimUser, maryUser, samUser);
            db.SaveChanges();

            // Tags
            var tags = new List<Tag>
            {
                new Tag { Name = "Holiday" },
                new Tag { Name = "Birthday" },
                new Tag { Name = "Wedding" },
                new Tag { Name = "Travel" },
                new Tag { Name = "Family" },
                new Tag { Name = "Friends" },
                new Tag { Name = "Work" },
                new Tag { Name = "School" },
                new Tag { Name = "Pets" },
                new Tag { Name = "Hobbies" },
                new Tag { Name = "Sports" },
                new Tag { Name = "Music" },
                new Tag { Name = "Movies" },
                new Tag { Name = "Food" },
                new Tag { Name = "Nature" },
                new Tag { Name = "Memories" },
                new Tag { Name = "Anniversary" },
                new Tag { Name = "Good Times" },
            };
            db.Tags.AddRange(tags);
            db.SaveChanges();

            // SubjectProfiles
            var subject1 = new SubjectProfile
            {
                Name = "Jim",
                DateOfBirth = new DateTime(1950, 5, 12),
                MaritalStatus = MaritalStatus.married,
                Description = "Father of Alice",
                UserId = jimUser.Id,
            };

            var subject2 = new SubjectProfile
            {
                Name = "Mary",
                DateOfBirth = new DateTime(1955, 3, 20),
                MaritalStatus = MaritalStatus.married,
                Description = "Mother of Bob",
                UserId = maryUser.Id,
            };

            var subject3 = new SubjectProfile
            {
                Name = "Sam",
                DateOfBirth = new DateTime(2010, 7, 15),
                MaritalStatus = MaritalStatus.single,
                Description = "Son of Chris",
                UserId = samUser.Id,
            };

            db.SubjectProfiles.AddRange(subject1, subject2, subject3);
            db.SaveChanges();

            // SubjectMembers
            db.SubjectMembers.AddRange(
                // Jim
                new SubjectMember
                {
                    SubjectId = subject1.Id,
                    MemberId = user1.Id,
                    Role = SubjectRole.creator,
                    DateEnrolled = DateTime.UtcNow,
                },
                new SubjectMember
                {
                    SubjectId = subject1.Id,
                    MemberId = jimUser.Id,
                    Role = SubjectRole.subject,
                    DateEnrolled = DateTime.UtcNow,
                },
                new SubjectMember
                {
                    SubjectId = subject1.Id,
                    MemberId = user2.Id,
                    Role = SubjectRole.member,
                    DateEnrolled = DateTime.UtcNow,
                },
                // Mary
                new SubjectMember
                {
                    SubjectId = subject2.Id,
                    MemberId = user2.Id,
                    Role = SubjectRole.creator,
                    DateEnrolled = DateTime.UtcNow,
                },
                new SubjectMember
                {
                    SubjectId = subject2.Id,
                    MemberId = maryUser.Id,
                    Role = SubjectRole.subject,
                    DateEnrolled = DateTime.UtcNow,
                },
                new SubjectMember
                {
                    SubjectId = subject2.Id,
                    MemberId = user1.Id,
                    Role = SubjectRole.member,
                    DateEnrolled = DateTime.UtcNow,
                },
                // Sam
                new SubjectMember
                {
                    SubjectId = subject3.Id,
                    MemberId = user3.Id,
                    Role = SubjectRole.creator,
                    DateEnrolled = DateTime.UtcNow,
                },
                new SubjectMember
                {
                    SubjectId = subject3.Id,
                    MemberId = samUser.Id,
                    Role = SubjectRole.subject,
                    DateEnrolled = DateTime.UtcNow,
                },
                new SubjectMember
                {
                    SubjectId = subject3.Id,
                    MemberId = user4.Id,
                    Role = SubjectRole.member,
                    DateEnrolled = DateTime.UtcNow,
                }
            );
            db.SaveChanges();

            // Stories
            var story1 = new Story
            {
                Title = "Jim's 70th Birthday",
                Body = "We celebrated Jim's 70th birthday with a big family party...",
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                EventDate = new DateTime(2020, 5, 12),
                CreatorId = user1.Id,
                SubjectId = subject1.Id,
            };

            var story2 = new Story
            {
                Title = "Mary's Graduation",
                Body = "Mary graduated with honours. Everyone was proud of her!",
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                EventDate = new DateTime(2020, 6, 1),
                CreatorId = user2.Id,
                SubjectId = subject2.Id,
            };

            var story3 = new Story
            {
                Title = "Family Trip to the Beach",
                Body = "We had a wonderful time at the beach last summer...",
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                EventDate = new DateTime(2020, 8, 15),
                CreatorId = user4.Id,
                SubjectId = subject3.Id,
            };
            db.Stories.AddRange(story1, story2, story3);
            db.SaveChanges();

            // StoryTags
            db.StoryTags.AddRange(
                new StoryTag
                {
                    StoryId = story1.Id,
                    TagId = tags.First(t => t.Name == "Birthday").Id,
                },
                new StoryTag
                {
                    StoryId = story1.Id,
                    TagId = tags.First(t => t.Name == "Family").Id,
                },
                new StoryTag
                {
                    StoryId = story2.Id,
                    TagId = tags.First(t => t.Name == "School").Id,
                },
                new StoryTag
                {
                    StoryId = story2.Id,
                    TagId = tags.First(t => t.Name == "Friends").Id,
                },
                new StoryTag
                {
                    StoryId = story3.Id,
                    TagId = tags.First(t => t.Name == "Holiday").Id,
                },
                new StoryTag { StoryId = story3.Id, TagId = tags.First(t => t.Name == "Travel").Id }
            );
            db.SaveChanges();

            // Media
            var media1 = new Media
            {
                FilePath = "/uploads/1a2ae731-d5f9-474c-93d6-2ad5098c2ee3.jpg",
                MediaType = "Image/jpeg",
                StoryId = story1.Id,
                UploadedBy = user1.Id,
                UploadDate = DateTime.UtcNow.AddDays(-10),
            };

            var media2 = new Media
            {
                FilePath = "/uploads/media/mary_graduation.mp4",
                MediaType = "video/mp4",
                StoryId = story2.Id,
                UploadedBy = user2.Id,
                UploadDate = DateTime.UtcNow.AddDays(-5),
            };

            var media3 = new Media
            {
                FilePath = "/uploads/media/family_beach.png",
                MediaType = "image/png",
                StoryId = story3.Id,
                UploadedBy = user4.Id,
                UploadDate = DateTime.UtcNow.AddDays(-2),
            };

            db.Media.AddRange(media1, media2, media3);
            db.SaveChanges();
        }
    }
}
