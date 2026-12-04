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
        private ITicketService _ticketService;

        public TicketController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateTicket(Guid projectId, TicketRequest request, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _ticketService.CreateTicket(userId, projectId, request, ct);

            return Ok(result);
        }

        [HttpGet("{projectId:guid}")]
        public async Task<IActionResult> GetProjectTickets([FromRoute] Guid projectId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _ticketService.GetTickets(userId, projectId, ct);

            return Ok(result);
        }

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
            await _ticketService.TakeTicket(GetCurrentUserId(), ticketId, ct);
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
