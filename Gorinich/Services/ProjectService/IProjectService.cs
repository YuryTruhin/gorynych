using Gorinich.Data;
using Gorinich.DTO.ModelsDTO;

namespace Gorinich.Services.ProjectService
{
    public interface IProjectService
    {
        public Task<List<ProjectDTO>> GetUserProjectListAsync(Guid currentUserId, Guid targetUserId, string currentUserRole, CancellationToken ct = default);
        public Task<List<ProjectDTO>> GetCheckProjectListAsync(CancellationToken ct = default);
    }
}
