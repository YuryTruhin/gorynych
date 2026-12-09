using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Data.AppDBContext
{
    public class AppDBContext : DbContext
    {
        public AppDBContext(DbContextOptions<AppDBContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<Attechment> Attechments => Set<Attechment>();
        public DbSet<Commit> Commits => Set<Commit>();
        public DbSet<Invite> Invites => Set<Invite>();
        public DbSet<Member> Members => Set<Member>();
        public DbSet<ProjectReview> ProjectReviews => Set<ProjectReview>();
        public DbSet<TicketReview> TicketReviews => Set<TicketReview>();
        public DbSet<TesterCode> TesterCodes => Set<TesterCode>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(e =>
            {
                e.HasKey(u => u.Id);

                e.Property(u => u.Login).IsRequired();
                e.Property(u => u.Email).IsRequired();
                e.Property(u => u.Role).HasConversion<string>();
                e.Property(u => u.Role).HasConversion<string>();

                e.Property("PasswordHash").IsRequired();

                e.HasIndex(u => u.Login).IsUnique();
                e.HasIndex(u => u.Email).IsUnique();
            });

            modelBuilder.Entity<RefreshToken>(e =>
            {
                e.HasKey(r => r.Id);

                e.Property(r => r.TokenHash).IsRequired().HasMaxLength(128);
                e.Property(r => r.CreatedAt).IsRequired();
                e.Property(r => r.ExpiresAt).IsRequired();
                e.Property(r => r.ReplacedByTokenHash).HasMaxLength(128);

                e.Ignore(r => r.IsActive);

                e.HasIndex(r => r.TokenHash).IsUnique();
                e.HasIndex(r => r.UserId);

                e.HasOne(r => r.User)
                 .WithMany()
                 .HasForeignKey(r => r.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Project>(e =>
            {
                e.HasKey(p => p.Id);

                e.Property(p => p.Language).HasConversion<string>();
                e.Property(p => p.Status).HasConversion<string>();
                e.Property(p => p.Link).IsRequired();
                e.Property(p => p.LastCommit).IsRequired(false);

                e.HasMany(p => p.Commits)
                 .WithOne(c => c.Project)
                 .HasForeignKey("ProjectId")
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasMany(p => p.Tickets)
                 .WithOne(t => t.Project)
                 .HasForeignKey("ProjectId")
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Member>(e =>
            {
                e.HasKey(m => m.Id);
                e.HasIndex(m => new { m.UserId, m.ProjectId }).IsUnique();

                e.Property(m => m.Role).HasConversion<string>();
                e.Property(m => m.JoinedAt).IsRequired();

                e.HasOne(m => m.User)
                 .WithMany()
                 .HasForeignKey(m => m.UserId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(m => m.Project)
                 .WithMany()
                 .HasForeignKey(m => m.ProjectId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Commit>(e =>
            {
                e.HasKey(c => c.Id);
                e.Property(c => c.Link).IsRequired();

                e.HasOne(c => c.Project)
                 .WithMany(p => p.Commits)
                 .HasForeignKey(c => c.ProjectId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(c => c.Member)
                 .WithMany()
                 .HasForeignKey(c => c.MemberId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Ticket>(e =>
            {
                e.HasKey(t => t.id);

                e.Property(t => t.status).HasConversion<string>();
                e.Property(t => t.Deadline).IsRequired();
                e.Property(t => t.Description).IsRequired();
                e.Property(t => t.Justification).IsRequired(false);
                e.Property(t => t.Priopity).IsRequired();

                e.HasOne(t => t.Commit)
                 .WithMany(c => c.Tickets)
                 .HasForeignKey(t => t.CommitId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(t => t.Attachments)
                 .WithOne(a => a.Ticket)
                 .HasForeignKey("TicketId")
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Attechment>(e =>
            {
                e.HasKey(a => a.Id);

                e.Property(a => a.Name).IsRequired();
                e.Property(a => a.Type).HasConversion<string>();
                e.Property(a => a.StorageKey).IsRequired();
                e.Property(a => a.SizeByte).IsRequired();

                e.HasIndex(a => a.StorageKey).IsUnique();
            });

            modelBuilder.Entity<Invite>(e =>
            {
                e.HasKey(i => i.Id);
                e.Property(i => i.Message).IsRequired();

                e.HasOne(i => i.User)
                 .WithMany()
                 .HasForeignKey(i => i.UserId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(i => i.Member)
                 .WithMany()
                 .HasForeignKey(i => i.MemberId)
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ProjectReview>(e =>
            {
                e.HasKey(r => r.Id);

                e.Property(r => r.Desision).HasConversion<string>();
                e.Property(r => r.CreatedAt).IsRequired();

                e.HasOne(r => r.User)
                 .WithMany()
                 .HasForeignKey(r => r.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(r => r.Project)
                 .WithMany()
                 .HasForeignKey(r => r.ProjectId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TicketReview>(e =>
            {
                e.HasKey(r => r.Id);

                e.Property(r => r.Desition).HasConversion<string>();
                e.Property(r => r.Comment).IsRequired().HasDefaultValue("");
                e.Property(r => r.CreatedAt).IsRequired();

                e.HasOne(r => r.User)
                 .WithMany()
                 .HasForeignKey(r => r.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(r => r.Ticket)
                 .WithMany()
                 .HasForeignKey(r => r.TicketId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TesterCode>(e =>
            {
                e.HasKey(tc => tc.Id);

                e.Property(tc => tc.Code)
                    .IsRequired()
                    .HasMaxLength(64);

                e.HasIndex(tc => tc.Code)
                    .IsUnique();

                e.Property(tc => tc.Status)
                    .IsRequired()
                    .HasConversion<string>();

                e.HasOne(tc => tc.User)
                    .WithMany()
                    .HasForeignKey(tc => tc.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}