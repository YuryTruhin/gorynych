using Gorinich.Data;

namespace Gorinich.Services.JWTService
{
    public interface IJwtService
    {
        public string GenerateToken(User user);
    }
}
