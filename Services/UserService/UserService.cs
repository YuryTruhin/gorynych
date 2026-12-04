using Gorinich.Data.AppDBContext;
using Gorinich.DTO.ModelsDTO;
using Microsoft.EntityFrameworkCore;

namespace Gorinich.Services.UserService
{
    public class UserService : IUserService
    {
        private AppDBContext _context;

        public UserService(AppDBContext appDB)
        {
            _context = appDB;
        }

        public async Task<List<UserDTO>> GetAllUsers(CancellationToken ct = default)
        {
            return await _context.Users.Select(u => new UserDTO
            {
                Id = u.Id.ToString(),
                Email = u.Email,
                Role = u.Role.ToString()
            }).ToListAsync();
        }
    }
}
