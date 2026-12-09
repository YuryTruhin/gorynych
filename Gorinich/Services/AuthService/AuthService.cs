using Gorinich.Controllers;
using Gorinich.Data;
using Gorinich.Data.AppDBContext;
using Gorinich.Data.Models;
using Gorinich.DTO.ModelsDTO;
using Gorinich.DTO.Request;
using Gorinich.DTO.Response;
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

            var now = DateTime.UtcNow;
            var stale = await _context.RefreshTokens
                .Where(x => x.UserId == user.Id && x.ExpiresAt <= now)
                .ToListAsync(ct);
            _context.RefreshTokens.RemoveRange(stale);

            var refreshToken = _jwtService.GenerateRefreshToken();
            _context.RefreshTokens.Add(CreateRefreshTokenEntity(user.Id, refreshToken));
            await _context.SaveChangesAsync(ct);

            return BuildResponse(user, refreshToken);
        }

        public async Task<LoginUserResponse> RefreshToken(RefreshTokenRequest request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                throw new UnauthorizedException("Недействительный refresh токен");
            }

            var hash = _jwtService.HashToken(request.RefreshToken);

            var stored = await _context.RefreshTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

            if (stored == null)
            {
                throw new UnauthorizedException("Недействительный refresh токен");
            }

            if (stored.RevokedAt != null)
            {
                var active = await _context.RefreshTokens
                    .Where(x => x.UserId == stored.UserId && x.RevokedAt == null)
                    .ToListAsync(ct);

                foreach (var t in active)
                {
                    t.RevokedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync(ct);
                throw new UnauthorizedException("Refresh токен уже использован, войдите заново");
            }

            if (stored.ExpiresAt <= DateTime.UtcNow)
            {
                throw new UnauthorizedException("Refresh токен истёк, войдите заново");
            }

            var newRefreshToken = _jwtService.GenerateRefreshToken();
            var newEntity = CreateRefreshTokenEntity(stored.UserId, newRefreshToken);

            stored.RevokedAt = DateTime.UtcNow;
            stored.ReplacedByTokenHash = newEntity.TokenHash;

            _context.RefreshTokens.Add(newEntity);
            await _context.SaveChangesAsync(ct);

            return BuildResponse(stored.User, newRefreshToken);
        }

        public async Task<bool> Logout(RefreshTokenRequest request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return true;
            }

            var hash = _jwtService.HashToken(request.RefreshToken);
            var stored = await _context.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

            if (stored != null && stored.RevokedAt == null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(ct);
            }

            return true;
        }

        public async Task<bool> RegUser(regData regData, CancellationToken ct = default)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = regData.email,
                Login = regData.login,
                Role = regData.Role,
                Name = regData.Nmae
            };

            user.PasswordHash = _hasher.HashPassword(user, regData.password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return true;

        }

        private RefreshToken CreateRefreshTokenEntity(Guid userId, string rawToken)
        {
            return new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TokenHash = _jwtService.HashToken(rawToken),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = _jwtService.GetRefreshTokenExpiry()
            };
        }

        private LoginUserResponse BuildResponse(User user, string refreshToken)
        {
            return new LoginUserResponse
            {
                Tocken = _jwtService.GenerateToken(user),
                RefreshToken = refreshToken,
                User = new UserDTO
                {
                    Id = user.Id.ToString(),
                    Email = user.Email,
                    Role = user.Role.ToString(),
                }
            };
        }
    }
}