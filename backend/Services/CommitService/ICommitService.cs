using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;

namespace Gorinich.Services.CommitService
{
    public interface ICommitService
    {
        public Task<Guid> CreateCommit(Guid CurrentUserId, Guid CurrentProjectId, SandCommitRequest commitData, CancellationToken ct);
        public Task<List<CommitDTO>> GetProjectCommits(Guid CurrentUserId, Guid CurrentProjectId, CancellationToken ct);
        public Task<List<CommitDTO>> GetSandingsCommits(Guid CurrentUserId, CancellationToken ct);
        public Task<CommitDetailDTO> GetCommit(Guid currentUserId, Guid commitId, CancellationToken ct);
    }
}
