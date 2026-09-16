using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class DatabaseRepository(AppDbContext dbContext)
    {
        public async Task<DatabaseEntity> AddDatabase(DatabaseEntity database)
        {
            await dbContext.Databases.AddAsync(database);
            await dbContext.SaveChangesAsync();

            return database;
        }

        public async Task<DatabaseEntity?> GetDatabaseById(Guid databaseId)
        {
            return await dbContext.Databases
                .Include(d => d.Project)
                .FirstOrDefaultAsync(d => d.Id == databaseId);
        }

        public async Task<IEnumerable<DatabaseEntity>> GetAllDatabases(Guid projectId)
        {
            return await dbContext.Databases.Where(d => d.ProjectId == projectId).ToListAsync();
        }

        public async Task UpdateDatabase(DatabaseEntity database)
        {
            dbContext.Databases.Update(database);
            await dbContext.SaveChangesAsync();
        }

        public async Task DeleteDatabase(Guid databaseId)
        {
            var database = await dbContext.Databases.FirstOrDefaultAsync(d => d.Id == databaseId);
            if (database != null)
            {
                dbContext.Databases.Remove(database);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
