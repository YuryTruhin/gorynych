using Gorinich.DTO.Request;
using Gorinich.DTO.Response;

namespace Gorinich.Services.AuthService
{
    public interface IAuthService
    {
        public Task<LoginUserResponse> LoginUser(LoginUserRequest request, CancellationToken ct = default);
    }
}
