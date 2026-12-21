using Gorinich.Data.Enums;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.ProjectReviewService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProjectReviewController : ControllerBase
    {
        private readonly IProjectReviewService _projectReviewService;

        public ProjectReviewController(IProjectReviewService projectReviewService)
        {
            _projectReviewService = projectReviewService;
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpPost("{projectId:guid}/accept")]
        public async Task<IActionResult> AcceptProject([FromRoute] Guid projectId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();
            await _projectReviewService.AcceptProject(userId, projectId, ct);
            return Ok();
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpPost("{projectId:guid}/reject")]
        public async Task<IActionResult> RejectProject([FromRoute] Guid projectId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();
            await _projectReviewService.RejectProject(userId, projectId, ct);
            return Ok();
        }

        [Authorize(Roles = "TESTER,ADMIN")]
        [HttpPost("{projectId:guid}/decision")]
        public async Task<IActionResult> ProcessDecision([FromRoute] Guid projectId, [FromQuery] ProjectStatus decision, CancellationToken ct)
        {
            var userId = GetCurrentUserId();
            await _projectReviewService.ProcessProjectDecision(userId, projectId, decision, ct);
            return Ok();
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