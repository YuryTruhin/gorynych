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
            if (!Enum.TryParse<ProgrammingLanguage>(projectRequest.Language, out var language))
            {
                throw new BadRequestException("");
            }

            var project = new Project
            {
                Id = Guid.NewGuid(),
                Name = projectRequest.Name,
                Language = language,
                Status = ProjectStatus.Pending,
                Link = projectRequest.Link,
                LastCommit = "",
            };
            await _context.Projects.AddAsync(project);
            await _context.SaveChangesAsync();

            await _memberService.CreateMember(MemberRole.Capitan, currentUserId, project.Id, ct);
            

            if (!projectRequest.Users.IsNullOrEmpty())
            {
                foreach (var user in projectRequest.Users)
                {

                    bool isCreated = await _inviteService.CreateInvite(currentUserId, user, project.Id, ct);
                    if (!isCreated) throw new BadRequestException("");
                }
            }
            

            await _context.SaveChangesAsync();

            return new ProjectDTO
            {
                Id = project.Id,
                Name = project.Name,
                Language = project.Language.ToString(),
                Status = project.Status.ToString(),
                Link = projectRequest.Link,
                LastCommit = "",
                TiketCount = 0

            };
            
        }

        public async Task<List<CommitDTO>> GetCommitsListAsync(CancellationToken ct = default)
        {
            var commits = await _context.Commits
                .Where(c => c.Project.Status == ProjectStatus.Sanding)
                .Select(c => new CommitDTO
                {
                    Id = c.Id,
                    Link = c.Link.ToString(),
                    GitId = c.GitId,
                    ProjectName = c.Project.Name,
                    TicketDetails = c.Tickets
                        .Select(t => new TicketDetailDTO
                        {
                            Id = t.id.ToString(),
                            DeadLine = t.Deadline,
                            Status = t.status.ToString(),
                            Description = t.Description,
                            Reason = t.Justification,
                            Priority = t.Priopity,
                            WorkerName = t.Member != null ? t.Member.User.Name : "Не назначен",
                        })
                        .ToList(),
                })
                .ToListAsync(ct);

            return commits;
        }

        public async Task<ProjectDTODatails> GetProjectDetail(Guid currentUserId, Guid useriId, Guid projectId, CancellationToken ct = default)
        {
            bool isOwner = currentUserId == useriId;

            if (!isOwner)
            {
                throw new ForbiddenException("У вас нет прав на просмотр проектов данного пользователя");
            }

            var targetUserExists = await _context.Users.AnyAsync(u => u.Id == useriId, ct);
            if (!targetUserExists)
            {
                throw new NotFoundException("Пользователь не найден");
            }

            var targetProject = await _context.Projects.AnyAsync(p => p.Id == projectId, ct);
            if (!targetProject)
            {
                throw new NotFoundException("Проект не найден");
            }

            var isUserInProject = await _context.Members
                .AnyAsync(m => m.ProjectId == projectId && m.UserId == useriId, ct);

            if (!isUserInProject)
            {
                throw new NotFoundException("Проект не найден у данного пользователя");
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
                            WorkerName = t.Member != null ? t.Member.User.Login : "Не назначен"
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

        public async Task<CommitDTO> GetCommitDatail(Guid commitId, CancellationToken ct = default)
        {
            var commit = await _context.Commits
                .Where(c => c.Id == commitId)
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
                            Status = t.status.ToString(),
                            Description = t.Description,
                            Reason = t.Justification,
                            Priority = t.Priopity,
                            WorkerName = t.Member != null ? t.Member.User.Name : "Не назначен"

                        
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (commit == null)
            {
                throw new NotFoundException("Коммит не найден");
            }

            return commit;
        }

        public async Task<List<ProjectDTO>> GetUserProjectListAsync(Guid currentUserId, Guid targetUserId, string currentUserRole, CancellationToken ct = default)
        {
            var targetUserExists = await _context.Users.AnyAsync(u => u.Id == targetUserId, ct);
            if (!targetUserExists)
            {
                throw new NotFoundException("Пользователь не найден");
            }

            bool isOwner = currentUserId == targetUserId;
            bool isAdmin = string.Equals(currentUserRole, "ADMIN", StringComparison.OrdinalIgnoreCase);

            if (!isOwner && !isAdmin)
            {
                throw new ForbiddenException("У вас нет прав на просмотр проектов данного пользователя");
            }

            var projects = await _context.Projects
                .Where(p => _context.Members.Any(m => m.ProjectId == p.Id && m.UserId == targetUserId))
                .Select(p => new ProjectDTO
                {
                    Id = p.Id,
                    Name = p.Name,
                    Language = p.Language.ToString(),
                    Status = p.Status.ToString(),
                    Link = p.Link.ToString(),
                    LastCommit = p.LastCommit.ToString(),
                    TiketCount = p.Tickets.Count()
                })
                .ToListAsync(ct);

            return projects;
        }
    }
}
