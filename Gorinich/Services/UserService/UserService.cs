using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Enums;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.UserService
{
    public class UserService : IUserService
    {
        private readonly AppDBContext _context;

        public UserService(AppDBContext appDB)
        {
            _context = appDB;
        }

        public async Task<List<UserDTO>> GetAllUsers(CancellationToken ct = default)
        {
            return await _context.Users
                .AsNoTracking()
                .Select(u => new UserDTO
                {
                    Id = u.Id.ToString(),
                    Email = u.Email,
                    Role = u.Role.ToString(),
                    Name = u.Name
                })
                .ToListAsync(ct);
        }

        public async Task<UserDTO> GetUser(Guid id, CancellationToken ct = default)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new UserDTO
                {
                    Id = u.Id.ToString(),
                    Email = u.Email,
                    Role = u.Role.ToString(),
                    Name = u.Name
                })
                .SingleOrDefaultAsync(ct);

            if (user == null)
            {
                throw new NotFoundException("Нет такого пользователя");
            }

            return user;
        }

        public async Task<UserDTO> UpdateUser(Guid id, ChangeUserInfo request, CancellationToken ct = default)
        {
            var user = await _context.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
            if (user == null)
            {
                throw new NotFoundException("Нет такого пользователя");
            }

            if (await _context.Users.AnyAsync(u => u.Id != id && u.Email == request.Email, ct))
            {
                throw new ConflictException("Этот email уже занят");
            }


            user.Name = request.Name;
            user.Email = request.Email;

            await _context.SaveChangesAsync(ct);

            return new UserDTO
            {
                Id = user.Id.ToString(),
                Email = user.Email,
                Role = user.Role.ToString(),
                Name = user.Name
            };
        }

        public async Task DeleteUser(Guid id, CancellationToken ct = default)
        {
            if (!await _context.Users.AnyAsync(u => u.Id == id, ct))
            {
                throw new NotFoundException("Нет такого пользователя");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);

            var captainProjectIds = await _context.Members
                .Where(m => m.UserId == id && m.Role == MemberRole.Capitan)
                .Select(m => m.ProjectId)
                .ToListAsync(ct);

            await _context.Invites
                .Where(i => i.Member.UserId == id || captainProjectIds.Contains(i.Member.ProjectId))
                .ExecuteDeleteAsync(ct);

            await _context.Tickets
                .Where(t => captainProjectIds.Contains(t.ProjectId))
                .ExecuteDeleteAsync(ct);

            await _context.Projects
                .Where(p => captainProjectIds.Contains(p.Id))
                .ExecuteDeleteAsync(ct);

            await _context.Users
                .Where(u => u.Id == id)
                .ExecuteDeleteAsync(ct);

            await transaction.CommitAsync(ct);
        }

        public async Task ChangeUserRole(Guid userId, UserRole role, CancellationToken ct = default)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);

            if (user == null)
            {
                throw new KeyNotFoundException($"Пользователь с Id {userId} не найден.");
            }

            if (user.Role == role)
            {
                return;
            }

            user.Role = role;

            await _context.SaveChangesAsync(ct);
        }

        public async Task<List<UserDTO>> GetWaitingUser(CancellationToken ct = default)
        {
            return await _context.Users
                .AsNoTracking()
                .Where(u => u.Status == UserStatus.WaitTesterAllow)
                .Select(u => new UserDTO
                {
                    Id = u.Id.ToString(),
                    Email = u.Email,
                    Name = u.Name,
                    Role = u.Role.ToString()
                })
                .ToListAsync(ct);
        }

        public async Task AproveUserApplication(Guid userid, CancellationToken ct = default)
        {
            var user = await GetUserWithApplication(userid, ct);

            user.Role = UserRole.TESTER;
            user.Status = UserStatus.Nothing;

            await _context.SaveChangesAsync(ct);
        }

        public async Task CanceUserApplication(Guid userid, CancellationToken ct = default)
        {
            var user = await GetUserWithApplication(userid, ct);

            user.Status = UserStatus.WaitTesterAllow;

            await _context.SaveChangesAsync(ct);
        }

        private async Task<User> GetUserWithApplication(Guid userid, CancellationToken ct)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userid, ct)
                ?? throw new KeyNotFoundException("Пользователь не найден");

            if (user.Status != UserStatus.WaitTesterAllow)
                throw new InvalidOperationException("У пользователя нет активной заявки");

            return user;
        }
    }
}