using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.DTO.Request;
using Gorinich.DTO.Response;
using Gorinich.DTO.ModelsDTO;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.AuthService;
using Gorinich.Services.JWTService;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gorinich
{
    public class AuthService : IAuthService
    {
        private AppDBContext _context;
        private readonly IPasswordHasher<User> _hasher;
        private IJwtService _jwtService;

        public AuthService(AppDBContext appDbContext, IJwtService jwtService, IPasswordHasher<User> hasher)
        {
            _context = appDbContext;
            _jwtService = jwtService;
            _hasher = hasher;
        }

        public async Task<LoginUserResponse> LoginUser(LoginUserRequest request, CancellationToken ct = default)
        {
            var email = request.Email.Trim().ToLower();
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Email.Trim().ToLower() == email, ct);

            if (user == null)
            {
                throw new UnauthorizedException("Неверный email или пароль");
            }

            var passwordResult = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedException("Неверный email или пароль");
            }

            var tocken = _jwtService.GenerateToken(user);

            var response = new LoginUserResponse
            {
                Tocken = tocken,
                User = new UserDTO
                {
                    Id = user.Id.ToString(),
                    Email = user.Email,
                    Role = user.Role.ToString(),
                }
            };

            return response;
        }
    }
}
