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

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);

            var project = new Project
            {
                Id = Guid.NewGuid(),
                Name = projectRequest.Name.Trim(),
                Language = language,
                Status = ProjectStatus.Pending,
                Link = projectRequest.Link,
                LastCommit = "",
            };

            await _context.Projects.AddAsync(project, ct);
            await _context.SaveChangesAsync(ct);

            await _memberService.CreateMember(MemberRole.Capitan, currentUserId, project.Id, ct);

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


        //ПЕРЕНЕСЕНО В КОМИТЫ, НЕ РАСКАМЕНТИРОВАТЬ ЭТОТ КОД, ОН НЕ НУЖЕН, НО ВДРУГ ПОНАДОБИТСЯ))
        //public async Task SandProject(Guid currentUserId, Guid projectId, SandCommitRequest request, CancellationToken ct = default)
        //{
        //    if (request == null || string.IsNullOrWhiteSpace(request.CommitId))
        //    {
        //        throw new BadRequestException("Не указан идентификатор коммита");
        //    }

        //    if (!await _context.Users.AnyAsync(u => u.Id == currentUserId, ct))
        //    {
        //        throw new NotFoundException("Пользователь не найден");
        //    }

        //    var project = await _context.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
        //        ?? throw new NotFoundException("Проект не найден");

        //    var member = await _context.Members
        //        .FirstOrDefaultAsync(m => m.UserId == currentUserId && m.ProjectId == projectId, ct)
        //        ?? throw new ForbiddenException("Вы не участник этого проекта");

        //    if (project.Status == ProjectStatus.Sanding)
        //    {
        //        throw new BadRequestException("Проект уже отправлен на проверку");
        //    }

        //    var gitId = request.CommitId.Trim();

        //    if (await _context.Commits.AnyAsync(c => c.ProjectId == projectId && c.GitId == gitId, ct))
        //    {
        //        throw new BadRequestException("Коммит с таким идентификатором уже отправлен");
        //    }

        //    var ticketIds = (request.Tickets ?? new List<Guid>()).Distinct().ToList();
        //    var tickets = await _context.Tickets
        //        .Where(t => t.ProjectId == projectId && ticketIds.Contains(t.id))
        //        .ToListAsync(ct);

        //    var commit = new Commit
        //    {
        //        Id = Guid.NewGuid(),
        //        GitId = gitId,
        //        Link = "",
        //        Status = CommitStatus.Pannding,
        //        ProjectId = projectId,
        //        MemberId = member.Id
        //    };

        //    await _context.Commits.AddAsync(commit, ct);

        //    foreach (var ticket in tickets)
        //    {
        //        ticket.CommitId = commit.Id;
        //    }

        //    project.Status = ProjectStatus.Sanding;
        //    project.LastCommit = gitId;

        //    await _context.SaveChangesAsync(ct);
        //}



        //public async Task<List<CommitDetailDTO>> GetCommitsListAsync(CancellationToken ct = default)
        //{
        //    var commits = await _context.Commits
        //        .Where(c => c.Project.Status == ProjectStatus.Sanding)
        //        .Select(c => new CommitDetailDTO
        //        {
        //            Id = c.Id,
        //            Link = c.Link.ToString(),
        //            GitId = c.GitId,
        //            ProjectName = c.Project.Name,
        //            TicketDetails = c.Tickets
        //                .Select(t => new TicketDetailDTO
        //                {
        //                    Id = t.id.ToString(),
        //                    DeadLine = t.Deadline,
        //                    Status = t.status.ToString(),
        //                    Description = t.Description,
        //                    Reason = t.Justification,
        //                    Priority = t.Priopity,
        //                    WorkerName = t.Member != null ? t.Member.User.Name : "Не назначен",
        //                })
        //                .ToList(),
        //        })
        //        .ToListAsync(ct);

        //    return commits;
        //}



        //public async Task<CommitDetailDTO> GetCommitDatail(Guid commitId, CancellationToken ct = default)
        //{
        //    var commit = await _context.Commits
        //        .Where(c => c.Id == commitId)
        //        .Select(c => new CommitDetailDTO
        //        {
        //            Id = c.Id,
        //            GitId = c.GitId,
        //            Link = c.Link,
        //            ProjectName = c.Project.Name,
        //            TicketDetails = c.Tickets
        //                .Select(t => new TicketDetailDTO
        //                {
        //                    Id = t.id.ToString(),
        //                    DeadLine = t.Deadline,
        //                    Status = t.status.ToString(),
        //                    Description = t.Description,
        //                    Reason = t.Justification,
        //                    Priority = t.Priopity,
        //                    WorkerName = t.Member != null ? t.Member.User.Name : "Не назначен"


        //                })
        //                .ToList()
        //        })
        //        .FirstOrDefaultAsync(ct);

        //    if (commit == null)
        //    {
        //        throw new NotFoundException("Коммит не найден");
        //    }

        //    return commit;
        //}
    }
}
