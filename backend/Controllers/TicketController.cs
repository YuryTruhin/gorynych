using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.TicketService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TicketController : ControllerBase
    {
        private readonly ITicketService _ticketService;

        public TicketController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> CreateTicket([FromQuery] Guid projectId, [FromQuery] Guid commitId, [FromForm] TicketRequest request, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _ticketService.CreateTicket(userId, projectId, commitId, request, ct);

            return Ok(result);
        }

        [HttpGet("attachment/{attachmentId:guid}")]
        public async Task<IActionResult> DownloadAttachment([FromRoute] Guid attachmentId, CancellationToken ct)
        {
            var (stream, name, contentType) = await _ticketService.GetAttachment(GetCurrentUserId(), attachmentId, ct);
            return File(stream, contentType, name);
        }

        [HttpGet("{projectId:guid}")]
        public async Task<IActionResult> GetProjectTickets([FromRoute] Guid projectId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _ticketService.GetTickets(userId, projectId, ct);

            return Ok(result);
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpDelete("{ticketId:guid}")]
        public async Task<IActionResult> DeleteTicket([FromRoute] Guid ticketId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            await _ticketService.DeleteTicket(userId, ticketId, ct);

            return NoContent();
        }

        [HttpPost("{ticketId:guid}/take")]
        public async Task<IActionResult> TakeTicket([FromRoute] Guid ticketId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            await _ticketService.TakeTicket(userId, ticketId, ct);

            return NoContent();
        }

        [HttpPost("{ticketId:guid}/pass")]
        public async Task<IActionResult> PassTicket([FromRoute] Guid ticketId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            await _ticketService.PassTicket(userId, ticketId, ct);
            return NoContent();
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpPost("{ticketId:guid}/accept")]
        public async Task<IActionResult> AcceptTicket([FromRoute] Guid ticketId, [FromBody] string comment, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            await _ticketService.AcceptTicket(userId, ticketId, comment, ct);

            return NoContent();
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpPost("{ticketId:guid}/reject")]
        public async Task<IActionResult> RejectTicket([FromRoute] Guid ticketId, [FromBody] string comment, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            await _ticketService.RejectTicket(userId, ticketId, comment, ct);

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