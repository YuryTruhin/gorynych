using Gorinich.Data;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.UserService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }
        [Authorize(Roles = "ADMIN, EXECUTOR, TESTER")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers(CancellationToken ct = default)
        {
            var result = await _userService.GetAllUsers(ct);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetUser(Guid id, CancellationToken ct = default)
        {
            if (!CanManage(id))
            {
                return Forbid();
            }

            var result = await _userService.GetUser(id, ct);
            return Ok(result);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] ChangeUserInfo request, CancellationToken ct = default)
        {
            if (!CanManage(id))
            {
                return Forbid();
            }

            var result = await _userService.UpdateUser(id, request, ct);
            return Ok(result);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct = default)
        {
            if (!CanManage(id))
            {
                return Forbid();
            }

            await _userService.DeleteUser(id, ct);
            return NoContent();
        }

        [Authorize(Roles = "ADMIN")]
        [HttpGet("wainting")]
        public async Task<IActionResult> GetWaitingUsers(CancellationToken ct = default)
        {
            var users = await _userService.GetWaitingUser(ct);

            return Ok(users);
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPost("wainting/{userid:guid}/aprove")]
        public async Task<IActionResult> AproveWaitingUser([FromRoute] Guid userid, CancellationToken ct = default)
        {
            await _userService.AproveUserApplication(userid, ct);
            return NoContent();
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPost("wainting/{userid:guid}/cancel")]
        public async Task<IActionResult> CancelWaitingUser([FromRoute] Guid userid, CancellationToken ct = default)
        {
            await _userService.CanceUserApplication(userid, ct);
            return NoContent();
        }

        private bool CanManage(Guid id)
        {
            if (User.IsInRole(nameof(UserRole.ADMIN)))
            {
                return true;
            }

            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var currentUserId) && currentUserId == id;
        }
    }
}
