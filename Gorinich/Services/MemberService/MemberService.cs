using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.Data.Models;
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

            await _context.Members.AddAsync(member);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
