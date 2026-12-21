using System.Security.Claims;
using Gorinich.DTO.ModelsDTO;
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

        [HttpPost]
        public async Task<IActionResult> CreateReview(Guid ticketId, [FromBody] TicketReviewData request, CancellationToken ct)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var userId))
                throw new UnauthorizedException("Не удалось определить пользователя");

            var id = await _reviewService.CreateReview(userId, ticketId, request, ct);
            return Ok(id);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateReview(Guid ticketId, [FromBody] TicketReviewData request, CancellationToken ct)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(claim, out var userId))
                throw new UnauthorizedException("Не удалось определить пользователя");

            await _reviewService.UpdateReview(userId, ticketId, request, ct);
            return Ok();
        }

        [HttpGet]
        public async Task<ActionResult<TicketReviewDTO>> GetReviewByTicketId(Guid ticketId, CancellationToken ct)
        {
            var reviews = await _reviewService.GetReviewsByTicketIds(new[] { ticketId }, ct);
            var review = reviews.FirstOrDefault();

            if (review == null)
                return NotFound("Ревью для данного тикета не найдено");

            return Ok(review);
        }

        [HttpPost("/api/tickets/reviews")]
        public async Task<ActionResult<List<TicketReviewDTO>>> GetReviewsByTicketIds([FromBody] List<Guid> ticketIds, CancellationToken ct)
        {
            if (ticketIds == null || ticketIds.Count == 0)
                return Ok(new List<TicketReviewDTO>());

            var reviews = await _reviewService.GetReviewsByTicketIds(ticketIds, ct);
            return Ok(reviews);
        }
    }
}