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
        private readonly AppDBContext _context;

        public MemberService(AppDBContext context)
        {
            _context = context;
        }

        public async Task CreateMember(MemberRole role, Guid userId, Guid projectId, CancellationToken ct = default)
        {
            if (!Enum.IsDefined(role))
            {
                throw new BadRequestException("Неизвестная роль участника");
            }

            if (!await _context.Users.AnyAsync(u => u.Id == userId, ct))
            {
                throw new NotFoundException("Пользователь не найден");
            }

            if (!await _context.Projects.AnyAsync(p => p.Id == projectId, ct))
            {
                throw new NotFoundException("Проект не найден");
            }

            if (await _context.Members.AnyAsync(m => m.UserId == userId && m.ProjectId == projectId, ct))
            {
                throw new BadRequestException("Пользователь уже является участником проекта");
            }

            var member = new Member
            {
                Id = Guid.NewGuid(),
                Role = role,
                JoinedAt = DateTime.UtcNow,
                UserId = userId,
                ProjectId = projectId,
            };

            await _context.Members.AddAsync(member, ct);
            await _context.SaveChangesAsync(ct);

        }

        public async Task<List<MemberDTO>> GetMembers(Guid projectId, CancellationToken ct = default)
        {
            if (!await _context.Projects.AnyAsync(p => p.Id == projectId, ct))
            {
                throw new NotFoundException("Проект не найден");
            }

            return await _context.Members
                .AsNoTracking()
                .Where(m => m.ProjectId == projectId)
                .OrderBy(m => m.JoinedAt)
                .Select(m => new MemberDTO
                {
                    JoinedAt = m.JoinedAt,
                    Role = m.Role.ToString(),
                    ProjectId = m.ProjectId,
                    Name = m.User.Name
                })
                .ToListAsync(ct);
        }
    }
}