using Gorinich.Data;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.ProjectService
{
    public interface IProjectService
    {
        public Task<List<ProjectDTO>> GetUserProjectListAsync(Guid currentUserId, Guid targetUserId, string currentUserRole, CancellationToken ct = default);
        public Task<ProjectDTODatails> GetProjectDetail(Guid currentUserId, Guid useriId, Guid projectId, CancellationToken ct = default);
        public Task<ProjectDTO> CreateProjectAsync(Guid currentUserId, CreateProjectRequest projectRequest,  CancellationToken ct = default);


        //public Task<List<CommitDetailDTO>> GetCommitsListAsync(CancellationToken ct = default);
        //public Task<CommitDetailDTO> GetCommitDatail(Guid commitId, CancellationToken ct = default);
        //public Task SandProject(Guid currentUserId, Guid projectId, SandCommitRequest request, CancellationToken ct = default);
    }
}
