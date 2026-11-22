using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.DTO.ModelsDTO;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;
using Gorinich.Data.Enums;

namespace Gorinich.Services.ProjectService
{
    public class ProjectService: IProjectService
    {
        private AppDBContext _context;

        public ProjectService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<List<ProjectDTO>> GetCheckProjectListAsync(CancellationToken ct = default)
        {
            var projects = await _context.Projects
                .Where(p => p.Status == ProjectStatus.Sanding)
                .Select(p => new ProjectDTO
                {
                    Id = p.Id,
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
