using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.DTO.ModelsDTO;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;
using Gorinich.Data.Enums;
using Gorinich.DTO.Request;
using Gorinich.Data.Models;
using Gorinich.Services.IviteService;
using Gorinich.Services.MemberService;
using Microsoft.IdentityModel.Tokens;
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

        public async Task<List<ProjectDTO>> GetCheckProjectListAsync(CancellationToken ct = default)
        {
            var projects = await _context.Projects
                .Where(p => p.Status == ProjectStatus.Sanding)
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
                .ToListAsync();
            return projects;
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
