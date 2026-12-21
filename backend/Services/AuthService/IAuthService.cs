using Gorinich.Controllers;
using Gorinich.DTO.Request;
using Gorinich.DTO.Response;

namespace Gorinich.Services.AuthService
{
    public interface IAuthService
    {
        public Task<LoginUserResponse> LoginUser(LoginUserRequest request, CancellationToken ct = default);

        public Task<bool> RegUser(regData regData, CancellationToken ct = default);
        Task<LoginUserResponse> RefreshToken(RefreshTokenRequest request, CancellationToken ct = default);
        Task<bool> Logout(RefreshTokenRequest request, CancellationToken ct = default);
    }
}
