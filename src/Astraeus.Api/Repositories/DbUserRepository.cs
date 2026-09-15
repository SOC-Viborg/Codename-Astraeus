using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class DbUserRepository(AppDbContext dbContext)
    {
        public async Task<DbUserEntity> AddDbUserAsync(DbUserEntity dbUser)
        {
            await dbContext.DbUsers.AddAsync(dbUser);
            await dbContext.SaveChangesAsync();
            return dbUser;
        }
        public async Task<DbUserEntity?> GetDbUserByIdAsync(Guid dbUserId)
        {
            return await dbContext.DbUsers
                .Include(u => u.Databases)
                .FirstOrDefaultAsync(d => d.Id == dbUserId);
        }

        public async Task<bool> UserExistsAsync(Guid projectId, string name)
        {
            return await dbContext.DbUsers.AnyAsync(d => d.ProjectId == projectId && d.Name == name);
        }

        public async Task<IEnumerable<DbUserEntity>> GetAllDbUsersAsync(Guid projectId)
        {
            return await dbContext.DbUsers.Where(d => d.ProjectId == projectId).ToListAsync();
        }

        public async Task UpdateDbUserAsync(DbUserEntity dbUser)
        {
            dbContext.DbUsers.Update(dbUser);
            await dbContext.SaveChangesAsync();
        }

        public async Task DeleteDbUserAsync(Guid dbUserId)
        {
            var dbUser = await dbContext.DbUsers.FirstOrDefaultAsync(d => d.Id == dbUserId);
            if (dbUser != null)
            {
                dbContext.DbUsers.Remove(dbUser);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
