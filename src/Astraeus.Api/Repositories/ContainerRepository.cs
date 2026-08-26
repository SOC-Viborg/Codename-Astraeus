using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class ContainerRepository(AppDbContext dbContext)
    {
        public async Task<ContainerEntity> AddContainerAsync(ContainerEntity container)
        {
            await dbContext.Containers.AddAsync(container);
            await dbContext.SaveChangesAsync();
            return container;
        }

        public async Task<ContainerEntity?> GetContainerByIdAsync(Guid containerId)
        {
            return await dbContext.Containers.FirstOrDefaultAsync(c => c.Id == containerId);
        }

        public async Task<ContainerEntity?> GetContainerByProjectIdAsync(Guid projectId)
        {
            return await dbContext.Containers.FirstOrDefaultAsync(c => c.ProjectId == projectId);
        }

        public async Task<IEnumerable<ContainerEntity>> GetAllContainersAsync()
        {
            return await dbContext.Containers.ToListAsync();
        }

        public async Task<IEnumerable<ContainerEntity>> GetAllContainersByProjectIdAsync(Guid projectId)
        {
            return await dbContext.Containers.Where(c => c.ProjectId == projectId).ToListAsync();
        }

        public async Task UpdateContainerAsync(ContainerEntity container)
        {
            dbContext.Containers.Update(container);
            await dbContext.SaveChangesAsync();
        }

        public async Task DeleteContainer(Guid containerId)
        {
            var container = await dbContext.Containers.FirstOrDefaultAsync(c => c.Id == containerId);
            if (container != null)
            {
                dbContext.Containers.Remove(container);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
