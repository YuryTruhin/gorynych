using Microsoft.AspNetCore.Mvc;
using Gorinich.Services.AuthService;
using Gorinich.DTO.Request;
using Gorinich.Data;

namespace Gorinich.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthColntroller : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthColntroller(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost]
        [Route("login")]
        public async Task<IActionResult> LoginUser([FromBody] LoginUserRequest request, CancellationToken ct = default)
        {
            var result = await _authService.LoginUser(request, ct);
            return Ok(result);
        }

        [HttpPost]
        [Route("register")]
        public async Task<IActionResult> RegUser([FromBody] regData regdata, CancellationToken ct = default)
        {
            bool res = await _authService.RegUser(regdata, ct);
            return Ok(res);
        }

        [HttpPost]
        [Route("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct = default)
        {
            var result = await _authService.RefreshToken(request, ct);
            return Ok(result);
        }

        [HttpPost]
        [Route("logout")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request, CancellationToken ct = default)
        {
            var res = await _authService.Logout(request, ct);
            return Ok(res);
        }
    }

    public class regData
    {
        public string email { get; set; }
        public string password { get; set; }
        public string login { get; set; }
        public string Nmae { get; set; }
        public UserRole Role { get; set; }
    }
}