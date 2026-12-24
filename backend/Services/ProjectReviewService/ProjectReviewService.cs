using Gorinich.Data.AppDBContext;
using Gorinich.Data;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.ProjectReviewService
{
    public class ProjectReviewService : IProjectReviewService
    {
        private readonly AppDBContext _appDBContext;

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
            var reviewer = await _appDBContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId &&
                    (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);
            if (reviewer == null)
                throw new ForbiddenException("Проверять проекты может только тестировщик или администратор");

            if (decision != ProjectStatus.Accepted && decision != ProjectStatus.Rejected)
                throw new BadRequestException("Решение по проекту должно быть Accepted или Rejected");

            var project = await _appDBContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct);
            if (project == null)
                throw new NotFoundException("Проект не найден");

            project.Status = decision;

            var review = await _appDBContext.ProjectReviews
                .FirstOrDefaultAsync(r => r.ProjectId == projectId && r.UserId == userId, ct);

            var user = await _appDBContext.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);

            if (user == null)
                throw new InvalidOperationException("Пользователь не найден");

            if (review != null)
            {
                review.Desision = decision;
                review.UserId = userId;
                review.CreatorName = user.Name;
            }
            else
            {
                review = new ProjectReview
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    ProjectId = projectId,
                    Desision = decision,
                    CreatorName = user.Name
                };

                await _appDBContext.ProjectReviews.AddAsync(review, ct);
            }

            await _appDBContext.SaveChangesAsync(ct);

            await _appDBContext.Commits
                .Where(c => c.ProjectId == projectId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommitStatus.Checked), ct);
        }
    }
}
