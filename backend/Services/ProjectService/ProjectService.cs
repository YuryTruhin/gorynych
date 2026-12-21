using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.IviteService;
using Gorinich.Services.MemberService;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System;
namespace Gorinich.Services.ProjectService
{
    public class ProjectService: IProjectService
    {
        private AppDBContext _context;
        private IInviteService _inviteService;
        private IMemberService _memberService;

        public ProjectService(AppDBContext context, IInviteService iinviteService, IMemberService memberService)
        {
            _context = context;
            _inviteService = iinviteService;
            _memberService = memberService;
        }

        public async Task<ProjectDTO> CreateProjectAsync(Guid currentUserId, CreateProjectRequest projectRequest, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(projectRequest.Name))
            {
                throw new BadRequestException("Название проекта не может быть пустым");
            }

            if (!Enum.TryParse<ProgrammingLanguage>(projectRequest.Language, ignoreCase: true, out var language)
                || !Enum.IsDefined(language))
            {
                throw new BadRequestException($"Неизвестный язык программирования: {projectRequest.Language}");
            }

            if (string.IsNullOrWhiteSpace(projectRequest.InitialCommitId))
            {
                throw new BadRequestException("Укажите ID исходного коммита GitHub");
            }

            var initialCommitId = projectRequest.InitialCommitId.Trim();
            if (initialCommitId.Length > 100 || initialCommitId.Any(char.IsControl))
            {
                throw new BadRequestException("ID исходного коммита имеет недопустимый формат");
            }

            var userExists = await _context.Users.AnyAsync(u => u.Id == currentUserId, ct);
            if (!userExists)
                throw new NotFoundException("Пользователь не найден");

            var projectLink = projectRequest.Link?.Trim();
            if (!Uri.TryCreate(projectLink, UriKind.Absolute, out var repositoryUri)
                || (repositoryUri.Scheme != Uri.UriSchemeHttps && repositoryUri.Scheme != Uri.UriSchemeHttp)
                || string.IsNullOrWhiteSpace(repositoryUri.Host))
            {
                throw new BadRequestException("Укажите корректную ссылку на репозиторий GitHub");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);

            var project = new Project
            {
                Id = Guid.NewGuid(),
                Name = projectRequest.Name.Trim(),
                Language = language,
                Status = ProjectStatus.Pending,
                Link = projectLink,
                LastCommit = initialCommitId,
            };

            await _context.Projects.AddAsync(project, ct);
            await _context.SaveChangesAsync(ct);

            await _memberService.CreateMember(MemberRole.Capitan, currentUserId, project.Id, ct);

            var captain = await _context.Members
                .AsNoTracking()
                .Where(m => m.ProjectId == project.Id && m.UserId == currentUserId)
                .Select(m => new { m.Id, UserName = m.User.Name })
                .FirstAsync(ct);

            var initialCommit = new Commit
            {
                Id = Guid.NewGuid(),
                GitId = initialCommitId,
                Link = BuildCommitLink(project.Link, initialCommitId),
                CreatorName = captain.UserName,
                Status = CommitStatus.Pannding,
                ProjectId = project.Id,
                MemberId = captain.Id
            };
            await _context.Commits.AddAsync(initialCommit, ct);
            await _context.SaveChangesAsync(ct);

            if (projectRequest.Users?.Any() == true)
            {
                foreach (var user in projectRequest.Users.Distinct())
                {
                    await _inviteService.CreateInvite(currentUserId, user, project.Id, ct);
                }
            }

            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return new ProjectDTO
            {
                Id = project.Id,
                Name = project.Name,
                Language = project.Language.ToString(),
                Status = project.Status.ToString(),
                Link = project.Link,
                LastCommit = project.LastCommit,
                TiketCount = 0
            };
        }

        private static string BuildCommitLink(string repositoryLink, string commitId)
        {
            var baseLink = repositoryLink.TrimEnd('/');
            var escapedCommitId = Uri.EscapeDataString(commitId);
            return baseLink.Contains("github.com", StringComparison.OrdinalIgnoreCase)
                ? $"{baseLink}/commit/{escapedCommitId}"
                : $"{baseLink}/-/commit/{escapedCommitId}";
        }

        public async Task DeleteProjeect(Guid currentUserId, Guid projectId, CancellationToken ct = default)
        {
            var member = await _context.Members
                .AsNoTracking()
                .Where(m => m.ProjectId == projectId && m.UserId == currentUserId)
                .Select(m => new { m.Id, m.Role })
                .FirstOrDefaultAsync(ct);

            if (member == null)
                throw new NotFoundException("Проект не найден");

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);

            if (member.Role == MemberRole.Capitan)
            {
                var storageKeys = await _context.Attechments
                    .Where(a => a.Ticket.ProjectId == projectId)
                    .Select(a => a.StorageKey)
                    .ToListAsync(ct);

                await _context.TicketReviews.Where(r => r.Ticket.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.Attechments.Where(a => a.Ticket.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.Tickets.Where(t => t.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.Commits.Where(c => c.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.Invites.Where(i => i.Member.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.ProjectReviews.Where(r => r.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.Members.Where(m => m.ProjectId == projectId).ExecuteDeleteAsync(ct);
                await _context.Projects.Where(p => p.Id == projectId).ExecuteDeleteAsync(ct);

                await transaction.CommitAsync(ct);

            }
            else
            {
                await _context.Tickets
                    .Where(t => t.MemberId == member.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.MemberId, (Guid?)null), ct);

                await _context.Commits
                    .Where(c => c.MemberId == member.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.MemberId, (Guid?)null), ct);

                await _context.Invites.Where(i => i.MemberId == member.Id).ExecuteDeleteAsync(ct);

                await _context.Members.Where(m => m.Id == member.Id).ExecuteDeleteAsync(ct);

                await transaction.CommitAsync(ct);
            }
        }

        public async Task<ProjectDTODatails> GetProjectDetail(Guid currentUserId, Guid useriId, Guid projectId, CancellationToken ct = default)
        {
            var isMember = await _context.Members
                .AnyAsync(m => m.ProjectId == projectId && m.UserId == currentUserId, ct);

            if (!isMember)
            {
                throw new NotFoundException("Проект не найден");
            }

            var projectDetails = await _context.Projects
                .Where(p => p.Id == projectId)
                .Select(p => new ProjectDTODatails
                {
                    Id = p.Id,
                    Name = p.Name,
                    Link = p.Link,
                    LastCommit = p.LastCommit,

                    Members = _context.Members
                        .Where(m => m.ProjectId == p.Id)
                        .Select(m => new MemberDTO
                        {
                            ProjectId = m.ProjectId,
                            Role = m.Role.ToString(),
                            JoinedAt = m.JoinedAt,
                            Name = m.User.Name
                        })
                        .ToList(),

                    Tickets = p.Tickets
                        .Select(t => new TicketDetailDTO
                        {
                            Id = t.id.ToString(),
                            DeadLine = t.Deadline,
                            Status = t.status.ToString(),
                            Description = t.Description,
                            Priority = t.Priopity,
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (projectDetails == null)
            {
                throw new NotFoundException("Проект не найден");
            }

            return projectDetails;
        }

        

        public async Task<List<ProjectDTO>> GetUserProjectListAsync(Guid currentUserId, Guid targetUserId, string currentUserRole, CancellationToken ct = default)
        {
            var targetUserExists = await _context.Users.AnyAsync(u => u.Id == targetUserId, ct);
            if (!targetUserExists)
                throw new NotFoundException("Пользователь не найден");

            bool isOwner = currentUserId == targetUserId;
            bool isAdmin = string.Equals(currentUserRole, "ADMIN", StringComparison.OrdinalIgnoreCase);
            bool seeAll = isOwner || isAdmin;

            var projects = await _context.Projects
                .Where(p => _context.Members.Any(m => m.ProjectId == p.Id && m.UserId == targetUserId))
                .Where(p => seeAll || _context.Members.Any(m => m.ProjectId == p.Id && m.UserId == currentUserId))
                .Select(p => new ProjectDTO
                {
                    Id = p.Id,
                    Name = p.Name,
                    Language = p.Language.ToString(),
                    Status = p.Status.ToString(),
                    Link = p.Link,
                    LastCommit = p.LastCommit,
                    TiketCount = p.Tickets.Count()
                })
                .ToListAsync(ct);

            return projects;
        }


       
    }
}
