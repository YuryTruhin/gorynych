using Gorinich.Data.Enums;

namespace Gorinich.Services.ProjectReviewService
{
    public interface IProjectReviewService
    {
        public Task AcceptProject(Guid userId, Guid projectId, CancellationToken ct = default);
        public Task RejectProject(Guid userId, Guid projectId, CancellationToken ct = default);
        public Task ProcessProjectDecision(Guid userId, Guid projectId, ProjectStatus decision, CancellationToken ct = default);
        
    }
}
