using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.CommitService
{
    public class CommitService : ICommitService
    {
        private readonly AppDBContext _context;

        public CommitService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<Guid> CreateCommit(Guid CurrentUserId, Guid CurrentProjectId, SandCommitRequest commitData, CancellationToken ct)
        {
            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.Id == CurrentProjectId, ct);

            if (project == null)
                throw new KeyNotFoundException("Проект не найден");

            var memberId = await _context.Members
                .Where(m => m.UserId == CurrentUserId && m.ProjectId == CurrentProjectId)
                .Select(m => (Guid?)m.Id)
                .FirstOrDefaultAsync(ct);

            if (memberId == null)
                throw new UnauthorizedAccessException("Вы не состоите в команде этого проекта");

            var gitId = commitData.CommitId.Trim();
            var ticketIds = (commitData.Tickets ?? new List<Guid>()).Distinct().ToList();

            var tickets = await _context.Tickets
                .Where(t => ticketIds.Contains(t.id))
                .ToListAsync(ct);

            if (tickets.Count != ticketIds.Count)
                throw new KeyNotFoundException("Некоторые тикеты не найдены");

            if (tickets.Any(t => t.ProjectId != CurrentProjectId))
                throw new ArgumentException("Тикет принадлежит другому проекту");

            if (tickets.Any(t => t.MemberId != memberId))
                throw new UnauthorizedAccessException("Можно отправить коммит только по своим тикетам");

            var commit = new Commit
            {
                Id = Guid.NewGuid(),
                GitId = gitId,
                Link = $"{project.Link.TrimEnd('/')}/commit/{gitId}",
                Status = CommitStatus.Pannding,
                ProjectId = CurrentProjectId,
                MemberId = memberId.Value
            };

            _context.Commits.Add(commit);

            foreach (var ticket in tickets)
                ticket.CommitId = commit.Id;

            project.LastCommit = gitId;

            await _context.SaveChangesAsync(ct);

            return commit.Id;
        }

        public async Task<List<CommitDTO>> GetCommits(Guid CurrentUserId, Guid CurrentProjectId, CancellationToken ct)
        {
            var projectExists = await _context.Projects
                .AnyAsync(p => p.Id == CurrentProjectId, ct);

            if (!projectExists)
                throw new KeyNotFoundException("Проект не найден");

            var hasAccess = await _context.Users
                .Where(u => u.Id == CurrentUserId)
                .AnyAsync(u =>
                    u.Role == UserRole.ADMIN ||
                    u.Role == UserRole.TESTER ||
                    _context.Members.Any(m => m.UserId == u.Id && m.ProjectId == CurrentProjectId),
                    ct);

            if (!hasAccess)
                throw new UnauthorizedAccessException("У вас нет доступа к этому проекту");

            var commits = await _context.Commits
                .AsNoTracking()
                .Where(c => c.ProjectId == CurrentProjectId)
                .Select(c => new CommitDTO
                {
                    Id = c.Id,
                    GitId = c.GitId,
                    Link = c.Link,
                    ProjectName = c.Project.Name,
                    TicketDetails = c.Tickets
                        .Select(t => new TicketDetailDTO
                        {
                            Id = t.id.ToString(),
                            DeadLine = t.Deadline,
                            WorkerName = t.Member != null ? t.Member.User.Name : "",
                            Description = t.Description,
                            Reason = t.Justification,
                            Priority = t.Priopity,
                            Status = t.status.ToString(),
                            Attachments = t.Attachments
                                .Select(a => new AttachedDTO())
                                .ToList()
                        })
                        .ToList()
                })
                .ToListAsync(ct);

            return commits;
        }
    }
}
