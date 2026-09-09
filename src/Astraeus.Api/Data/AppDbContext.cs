using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        //public DbSet<UserEntity> Users { get; set; }
        public DbSet<ProjectEntity> Projects { get; set; }
        public DbSet<DatabaseEntity> Databases { get; set; }
        public DbSet<DbUserEntity> DbUsers { get; set; }
        public DbSet<ContainerEntity> Containers { get; set; }
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<InvitationEntity> Invitations { get; set; }
        public DbSet<ProjectPermissionEntity> ProjectPermissions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProjectEntity>()
                .HasIndex(p => p.CodeName)
                .IsUnique();

            modelBuilder.Entity<ProjectEntity>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.OwnedProjects)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<DatabaseEntity>()
                .HasOne(d => d.Project)
                .WithMany(p => p.Databases)
                .HasForeignKey(d => d.ProjectId);

            modelBuilder.Entity<DatabaseEntity>()
                .HasIndex(d => new { d.ProjectId, d.Name })
                .IsUnique();

            modelBuilder.Entity<DatabaseEntity>()
                .HasOne(d => d.DbUser)
                .WithMany(u => u.Databases)
                .HasForeignKey(d => d.DbUserId);

            modelBuilder.Entity<DbUserEntity>()
                .HasIndex(u => new { u.ProjectId, u.Name })
                .IsUnique();

            modelBuilder.Entity<DbUserEntity>()
                .HasOne(u => u.Project)
                .WithMany()
                .HasForeignKey(u => u.ProjectId);

            modelBuilder.Entity<ContainerEntity>()
                .HasOne(c => c.Project)
                .WithOne(p => p.Container)
                .HasForeignKey<ContainerEntity>(c => c.ProjectId);

            modelBuilder.Entity<ContainerEntity>()
                .HasIndex(c => c.ProjectId)
                .IsUnique();

            modelBuilder.Entity<ContainerEntity>()
               .Property(c => c.DatabaseVersion)
               .HasConversion<string>();

            modelBuilder.Entity<ContainerEntity>()
               .Property(c => c.State)
               .HasConversion<string>();

            modelBuilder.Entity<InvitationEntity>()
                .HasOne(i => i.Project)
                .WithMany(p => p.Invitations)
                .HasForeignKey(i => i.ProjectId);

            modelBuilder.Entity<InvitationEntity>()
                .HasOne(i => i.InvitedByUser)
                .WithMany()
                .HasForeignKey(i => i.InvitedByUserId);

            modelBuilder.Entity<InvitationEntity>()
                .HasIndex(i => i.Token)
                .IsUnique();

            modelBuilder.Entity<ProjectPermissionEntity>()
                .HasOne(pp => pp.Project)
                .WithMany(p => p.Permissions)
                .HasForeignKey(pp => pp.ProjectId);

            modelBuilder.Entity<ProjectPermissionEntity>()
                .HasOne(pp => pp.User)
                .WithMany(u => u.Permissions)
                .HasForeignKey(pp => pp.UserId);

            modelBuilder.Entity<ProjectPermissionEntity>()
                .Property(pp => pp.Permission)
                .HasConversion<string>();
        }
    }
}
