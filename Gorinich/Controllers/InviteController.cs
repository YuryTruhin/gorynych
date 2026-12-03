using Gorinich.Middleware.Exceptions;
using Gorinich.Services.IviteService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class InviteController : ControllerBase
    {
        private readonly IInviteService _inviteService;

        public InviteController(IInviteService inviteService)
        {
            _inviteService = inviteService;
        }

        [HttpGet("invites/{id:guid}")]
        public async Task<IActionResult> GetAllInvites([FromRoute] Guid id, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId != id)
            {
                throw new ForbiddenException("У вас нет прав на просмотр приглашений этого пользователя");
            }

            var result = await _inviteService.GetAllInvites(id, ct);

            return Ok(result);
        }

        [HttpPost("projects/{projectId:guid}/invites/{userId:guid}")]
        public async Task<IActionResult> CreateInvite([FromRoute] Guid projectId, [FromRoute] Guid userId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            await _inviteService.CreateInvite(currentUserId, userId, projectId, ct);

            return NoContent();
        }

        [HttpPost("invites/{inviteId:guid}/accept")]
        public async Task<IActionResult> AcceptInvite([FromRoute] Guid inviteId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            await _inviteService.AcceptInvite(currentUserId, inviteId, ct);

            return NoContent();
        }

        [HttpPost("invites/{inviteId:guid}/reject")]
        public async Task<IActionResult> RejectInvite([FromRoute] Guid inviteId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            await _inviteService.RejectInvite(currentUserId, inviteId, ct);

            return NoContent();
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdClaim, out var currentUserId))
            {
                throw new UnauthorizedException("Некорректный токен: отсутствует ID пользователя");
            }

            return currentUserId;
        }
    }
}