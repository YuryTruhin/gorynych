using Gorinich.Data;

namespace Gorinich.Services.JWTService
{
    public interface IJwtService
    {
        public string GenerateToken(User user);
        string GenerateRefreshToken();
        string HashToken(string token);
        DateTime GetRefreshTokenExpiry();
    }
}
