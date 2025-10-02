using MemoryApp.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MemoryApp.Data.Repositories;

public class DatabaseContext : DbContext
{
    // authentication store
    public DbSet<User> Users { get; set; }
    public DbSet<ForgotPassword> ForgotPasswords { get; set; }

    // stories store
    public DbSet<Story> Stories { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<StoryTag> StoryTags { get; set; }
    public DbSet<Media> Media { get; set; }
    public DbSet<SubjectMember> SubjectMembers { get; set; }
    public DbSet<SubjectProfile> SubjectProfiles { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<SubjectInvite> SubjectInvites { get; set; }

    // Constructor that accepts DbContextOptions, typically used with Dependency Injection
    public DatabaseContext(DbContextOptions<DatabaseContext> options)
        : base(options) { }

    // Configure the context with logging - remove in production
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            Console.WriteLine("DatabaseContext is not configured. Using default options.");
            // Add logging for development (remove in production)
            optionsBuilder
                .LogTo(Console.WriteLine, LogLevel.Information)
                .EnableSensitiveDataLogging();
        }
    }

    public static DbContextOptionsBuilder<DatabaseContext> OptionsBuilder => new();

    // Convenience method to recreate the database thus ensuring the new database takes
    // account of any changes to Models or DatabaseContext. ONLY to be used in development
    public void Initialise()
    {
        Database.EnsureDeleted();
        Database.EnsureCreated();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        //  configure user entity
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Name).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(255).IsRequired();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        // Configure Story entity
        modelBuilder.Entity<Story>(entity =>
        {
            entity.Property(s => s.Title).HasMaxLength(200).IsRequired();
            entity.Property(s => s.Body).HasMaxLength(5000);
        });

        // Configure Tag entities
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.Property(t => t.Name).HasMaxLength(50).IsRequired();
            entity.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<StoryTag>(entity =>
        {
            entity.HasIndex(st => new { st.StoryId, st.TagId }).IsUnique();
        });

        // Story relationships
        modelBuilder
            .Entity<Story>()
            .HasOne(s => s.Creator)
            .WithMany(u => u.StoriesCreated)
            .HasForeignKey(s => s.CreatorId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder
            .Entity<Story>()
            .HasOne(s => s.Subject)
            .WithMany(u => u.StoriesWhereSubject)
            .HasForeignKey(s => s.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        // StoryTag relationships (many-to-many junction table)
        modelBuilder.Entity<StoryTag>().HasKey(st => st.Id);
        modelBuilder
            .Entity<StoryTag>()
            .HasOne(st => st.Story)
            .WithMany(s => s.StoryTags)
            .HasForeignKey(st => st.StoryId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder
            .Entity<StoryTag>()
            .HasOne(st => st.Tag)
            .WithMany(t => t.StoryTags)
            .HasForeignKey(st => st.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        // SubjectMember relationships (self-referencing many-to-many)
        modelBuilder.Entity<SubjectMember>().HasKey(sm => sm.Id);
        modelBuilder
            .Entity<SubjectMember>()
            .HasOne(sm => sm.Member)
            .WithMany(u => u.SubjectMemberships)
            .HasForeignKey(sm => sm.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder
            .Entity<SubjectMember>()
            .HasOne(sm => sm.Subject)
            .WithMany(u => u.Members)
            .HasForeignKey(sm => sm.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        // Add unique constraint to prevent duplicate story-tag combinations
        modelBuilder.Entity<StoryTag>().HasIndex(st => new { st.StoryId, st.TagId }).IsUnique();

        // Add unique constraint to prevent duplicate member-subject combinations
        modelBuilder
            .Entity<SubjectMember>()
            .HasIndex(sm => new
            {
                sm.MemberId,
                sm.SubjectId,
                sm.Role,
            })
            .IsUnique();
        modelBuilder
            .Entity<SubjectMember>()
            .Property(sm => sm.Role)
            .HasDefaultValue(SubjectRole.subject);

        // Configure SubjectProfile entity
        modelBuilder.Entity<SubjectProfile>(entity =>
        {
            entity.Property(sp => sp.Name).HasMaxLength(100).IsRequired();
            entity.Property(sp => sp.Description).HasMaxLength(500);
            entity.Property(sp => sp.Diagnosis).HasMaxLength(200);
            entity.Property(sp => sp.ImageUrl).HasMaxLength(255);
            entity.Property(sp => sp.DateOfBirth).IsRequired();
            entity
                .HasOne(sp => sp.User)
                .WithMany(u => u.OwnedSubjects)
                .HasForeignKey(sp => sp.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasMany(sp => sp.StoriesWhereSubject)
                .WithOne(s => s.Subject)
                .HasForeignKey(s => s.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure indexes for performance
        modelBuilder.Entity<Story>().HasIndex(s => s.CreatedAt);
        modelBuilder.Entity<Story>().HasIndex(s => new { s.CreatorId, s.CreatedAt });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.Property(c => c.Body).IsRequired();
            entity
                .HasOne(c => c.Story)
                .WithMany(s => s.Comments)
                .HasForeignKey(c => c.StoryId)
                .OnDelete(DeleteBehavior.Cascade);
            entity
                .HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SubjectInvite>(entity =>
        {
            entity
                .HasOne(i => i.Subject)
                .WithMany(s => s.Invites)
                .HasForeignKey(i => i.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(i => i.InvitedByUser)
                .WithMany(u => u.InvitesSent)
                .HasForeignKey(i => i.InvitedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(i => new { i.SubjectId, i.Email }).IsUnique();
        });
    }
}
