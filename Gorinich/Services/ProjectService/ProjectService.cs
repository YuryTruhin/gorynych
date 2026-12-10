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

        public async Task DeleteUserFromProject(Guid currentUser, Guid userId, Guid projectId, CancellationToken ct = default)
        {
            var isCaptain = await _context.Members.AnyAsync(
                m => m.ProjectId == projectId
                  && m.UserId == currentUser
                  && m.Role == MemberRole.Capitan, ct);

            if (!isCaptain)
                throw new BadRequestException("Удалять участников может только капитан проекта");

            if (currentUser == userId)
                throw new BadRequestException("Капитан не может удалить сам себя");

            var member = await _context.Members.FirstOrDefaultAsync(
                m => m.ProjectId == projectId && m.UserId == userId, ct)
                ?? throw new NotFoundException("Пользователь не является участником этого проекта");

            var invites = await _context.Invites
                .Where(i => i.MemberId == member.Id)
                .ToListAsync(ct);

            _context.Invites.RemoveRange(invites);
            _context.Members.Remove(member);

            await _context.SaveChangesAsync(ct);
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
