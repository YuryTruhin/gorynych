using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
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
                .Include(p => p.Commits)
                .FirstOrDefaultAsync(p => p.Id == CurrentProjectId, ct);

            if (project == null)
                throw new NotFoundException("Проект не найден");

            var member = await _context.Members
                .Where(m => m.UserId == CurrentUserId && m.ProjectId == CurrentProjectId)
                .Select(m => new
                {
                    m.Id,
                    UserName = m.User.Name
                })
                .FirstOrDefaultAsync(ct);

            if (member == null)
                throw new UnauthorizedException("Вы не состоите в команде этого проекта");

            var gitId = commitData.CommitId.Trim();
            var ticketIds = (commitData.Tickets ?? new List<Guid>()).Distinct().ToList();

            var tickets = await _context.Tickets
                .Where(t => ticketIds.Contains(t.id))
                .ToListAsync(ct);

            if (tickets.Count != ticketIds.Count)
                throw new NotFoundException("Некоторые тикеты не найдены");

            if (tickets.Any(t => t.ProjectId != CurrentProjectId))
                throw new BadRequestException("Тикет принадлежит другому проекту");

            if (tickets.Any(t => t.MemberId != member.Id))
                throw new UnauthorizedException("Можно отправить коммит только по своим тикетам");

            var commit = new Commit
            {
                Id = Guid.NewGuid(),
                GitId = gitId,
                Link = $"{project.Link.TrimEnd('/')}/commit/{gitId}",
                CreatorName = member.UserName,
                Status = CommitStatus.Pannding,
                ProjectId = CurrentProjectId,
                MemberId = member.Id,
                Tickets = tickets,
            };

            project.Commits.Add(commit);
            _context.Commits.Add(commit);

            foreach (var ticket in tickets)
            {
                ticket.CommitId = commit.Id;
                ticket.GitId = gitId;
                ticket.status = TicketStatus.Chek;
            }

            project.LastCommit = gitId;

            await _context.SaveChangesAsync(ct);

            return commit.Id;
        }



        public async Task<List<CommitDTO>> GetProjectCommits(Guid CurrentUserId, Guid CurrentProjectId, CancellationToken ct)
        {
            var projectExists = await _context.Projects
                .AnyAsync(p => p.Id == CurrentProjectId, ct);

            if (!projectExists)
                throw new NotFoundException("Проект не найден");

            var hasAccess = await _context.Users
                .Where(u => u.Id == CurrentUserId)
                .AnyAsync(u =>
                    u.Role == UserRole.ADMIN ||
                    u.Role == UserRole.TESTER ||
                    _context.Members.Any(m => m.UserId == u.Id && m.ProjectId == CurrentProjectId),
                    ct);

            if (!hasAccess)
                throw new UnauthorizedException("У вас нет доступа к этому проекту");

            var commits = await _context.Commits
                .AsNoTracking()
                .Where(c => c.ProjectId == CurrentProjectId)
                .Select(c => new CommitDTO
                {
                    Id = c.Id,
                    GitId = c.GitId,
                    ProjectName = c.Project.Name,
                    TicketsCount = 0,
                    Status = c.Status.ToString()
                })
                .ToListAsync(ct);

            return commits;
        }

        public async Task<List<CommitDTO>> GetSandingsCommits(Guid CurrentUserId, CancellationToken ct)
        {
            var hasAccess = await _context.Users
                .AnyAsync(u => u.Id == CurrentUserId &&
                               (u.Role == UserRole.ADMIN || u.Role == UserRole.TESTER), ct);

            if (!hasAccess)
                throw new UnauthorizedException("Доступ только для тестировщика или админа");

            var commits = await _context.Commits
                .Where(c => c.Status == CommitStatus.Pannding)
                .Select(c => new CommitDTO
                {
                    Id = c.Id,
                    GitId = c.GitId,
                    ProjectName = c.Project.Name,
                    TicketsCount = 0,
                    Status = c.Status.ToString()
                })
                .ToListAsync(ct);

            return commits;
        }
        public async Task<CommitDetailDTO> GetCommit(Guid currentUserId, Guid commitId, CancellationToken ct)
        {
            var projectId = await _context.Commits
                .Where(c => c.Id == commitId)
                .Select(c => (Guid?)c.ProjectId)
                .FirstOrDefaultAsync(ct);

            if (projectId == null)
                throw new NotFoundException("Коммит не найден");

            var hasAccess = await _context.Users
                .Where(u => u.Id == currentUserId)
                .AnyAsync(u =>
                    u.Role == UserRole.ADMIN ||
                    u.Role == UserRole.TESTER ||
                    _context.Members.Any(m => m.UserId == u.Id && m.ProjectId == projectId.Value),
                    ct);

            if (!hasAccess)
                throw new UnauthorizedException("У вас нет доступа к этому коммиту");

            var commit = await _context.Commits
                .AsNoTracking()
                .Where(c => c.Id == commitId)
                .Select(c => new CommitDetailDTO
                {
                    Id = c.Id,
                    ProjectId = c.ProjectId,
                    ProjectStatus = c.Project.Status.ToString(),
                    GitId = c.GitId,
                    Link = c.Link,
                    ProjectName = c.Project.Name,
                    TicketDetails = c.Tickets
                        .Select(t => new TicketDetailDTO
                        {
                            Id = t.id.ToString(),
                            DeadLine = t.Deadline,
                            WorkerName = t.Member != null ? t.Member.User.Name : null,
                            Description = t.Description,
                            Reason = t.Justification,
                            Priority = t.Priopity,
                            Status = t.status.ToString(),
                            Attachments = t.Attachments
                                .Select(a => new AttachedDTO
                                {
                                    Id = a.Id.ToString(),
                                    Name = a.Name,
                                    Type = a.Type.ToString(),
                                    SizeByte = a.SizeByte
                                })
                                .ToList()
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(ct);

            return commit;
        }
    }
}
