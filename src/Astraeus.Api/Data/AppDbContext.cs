using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<ProjectEntity> Projects { get; set; }
        public DbSet<DatabaseEntity> Databases { get; set; }
        public DbSet<ContainerEntity> Containers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProjectEntity>()
                .HasIndex(p => new { p.OwnerId, p.Name })
                .IsUnique();

            modelBuilder.Entity<DatabaseEntity>()
                .HasOne(d => d.Project)
                .WithMany(p => p.Databases)
                .HasForeignKey(d => d.ProjectId);

            modelBuilder.Entity<DatabaseEntity>()
                .HasIndex(d => new { d.ProjectId, d.Name })
                .IsUnique();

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
        }
    }
}
