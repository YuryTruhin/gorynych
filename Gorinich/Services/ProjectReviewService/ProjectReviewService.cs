
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.ProjectReviewService
{
    public class ProjectReviewService : IProjectReviewService
    {
        private AppDBContext _appDBContext;

        public ProjectReviewService(AppDBContext appDBContext)
        {
            _appDBContext = appDBContext;
        }

        public async Task AcceptProject(Guid userId, Guid projectId, CancellationToken ct = default)
        {
            await ProcessProjectDecision(userId, projectId, ProjectStatus.Accepted, ct);
        }

        public async Task RejectProject(Guid userId, Guid projectId, CancellationToken ct = default)
        {
            await ProcessProjectDecision(userId, projectId, ProjectStatus.Rejected, ct);
        }

        public async Task ProcessProjectDecision(Guid userId, Guid projectId, ProjectStatus decision, CancellationToken ct = default)
        {
            var userExists = await _appDBContext.Users.AnyAsync(u => u.Id == userId, ct);
            if (!userExists)
                throw new NotFoundException("Пользователь не найден");

            var project = await _appDBContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct);
            if (project == null)
                throw new NotFoundException("Проект не найден");

            project.Status = decision;

            var review = new ProjectReview
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ProjectId = projectId,
                Desision = decision
            };

            _appDBContext.ProjectReviews.Add(review);

            await _appDBContext.SaveChangesAsync(ct);
        }

    }
}
