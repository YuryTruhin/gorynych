using Microsoft.AspNetCore.Mvc;
using Gorinich.Services.AuthService;
using Gorinich.DTO.Request;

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
    }
}
