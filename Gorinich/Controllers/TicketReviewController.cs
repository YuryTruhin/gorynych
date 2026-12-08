using System.Security.Claims;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.TicketReviewService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gorinich.Controllers
{
    [Authorize(Roles = "TESTER,ADMIN")]
    [ApiController]
    [Route("api/ticket/{ticketId:guid}/review")]
    public class TicketReviewController : ControllerBase
    {
        private readonly ITicketReviewService _reviewService;

        public TicketReviewController(ITicketReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        //возможно не понадобится вообще, так как в тикете уже есть принять отклонить
        [HttpPost]
        public async Task<IActionResult> CreateReview(Guid ticketId, [FromBody] TicketReviewData request, CancellationToken ct)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var userId))
                throw new UnauthorizedException("Не удалось определить пользователя");

            var id = await _reviewService.CreateReview(userId, ticketId, request, ct);
            return Ok(id);
        }
    }
}
