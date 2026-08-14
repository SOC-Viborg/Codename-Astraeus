using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<ProjectEntity> Projects { get; set; }
        public DbSet<DatabaseEntity> Databases { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProjectEntity>()
                .HasMany(p => p.Databases)
                .WithOne(d => d.Project)
                .HasForeignKey(d => d.ProjectId);

            modelBuilder.Entity<ProjectEntity>()
               .Property(p => p.DatabaseVersion)
               .HasConversion<string>();

            modelBuilder.Entity<ProjectEntity>()
                .HasIndex(p => new { p.OwnerId, p.Name })
                .IsUnique();

            //modelBuilder.Entity<ProjectEntity>()
            //    .HasIndex(p => p.ContainerPort)
            //    .IsUnique();

            modelBuilder.Entity<DatabaseEntity>()
                .HasIndex(p => new { p.ProjectId, p.Name })
                .IsUnique();
        }
    }
}
