using Gorinich.Data;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.ProjectService
{
    public interface IProjectService
    {
        public Task<List<ProjectDTO>> GetUserProjectListAsync(Guid currentUserId, Guid targetUserId, string currentUserRole, CancellationToken ct = default);
        public Task<ProjectDTODatails> GetProjectDetail(Guid currentUserId, string currentUserRole, Guid useriId, Guid projectId, CancellationToken ct = default);
        public Task<List<ProjectDTO>> GetCheckProjectListAsync(CancellationToken ct = default);
        public Task<ProjectDTO> CreateProjectAsync(Guid currentUserId, CreateProjectRequest projectRequest,  CancellationToken ct = default);

    }
}
