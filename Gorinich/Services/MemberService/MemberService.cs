using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.MemberService
{
    public class MemberService : IMemberService
    {
        private AppDBContext _context;

        public MemberService(AppDBContext context)
        {
            _context = context;
        }

        public async Task<bool> CreateMember(MemberRole role, Guid userId, Guid projectId, CancellationToken ct = default)
        {
            var user = _context.Users.AnyAsync(u => u.Id == userId);
            if (user == null)
            {
                throw new NotFoundException("");
            }

            var project = _context.Projects.AnyAsync( p => p.Id == projectId);
            if (project == null)
            {
                throw new NotFoundException("");
            }

            var member = new Member
            {
                Id = Guid.NewGuid(),
                Role = role,
                JoinedAt = DateTime.UtcNow,
                UserId = userId,
                ProjectId = projectId,
            };

            _context.Members.Add(member);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<MemberDTO>> GetMembers(Guid projectId, CancellationToken ct = default)
        {
            if (!await _context.Projects.AnyAsync(p => p.Id == projectId, ct))
            {
                throw new NotFoundException("Проект не найден");
            }

            var members = await _context.Members
                .Where(m => m.ProjectId == projectId)
                .Select(m => new MemberDTO
                {
                    JoinedAt = m.JoinedAt,
                    Role = m.Role.ToString(),
                    ProjectId = m.ProjectId,
                    Name = m.User.Name
                })
                .ToListAsync(ct);

            return members;
        }
    }
}
