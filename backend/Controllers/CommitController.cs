using Gorinich.Data;
using Gorinich.DTO.Request;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.CommitService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CommitController : ControllerBase
    {
        private ICommitService _commitrService;

        public CommitController(ICommitService commitrService)
        {
            _commitrService = commitrService;
        }

        [HttpGet]
        public async Task<IActionResult> GetSandingsCommits(CancellationToken ct)
        {
            bool hasAccess = User.IsInRole(nameof(UserRole.ADMIN)) || User.IsInRole(nameof(UserRole.TESTER));
            if (!hasAccess)
            {
                throw new ForbiddenException("У вас нет прав для просмотра этого списка");
            }

            var userId = GetCurrentUserId();

            var result = await _commitrService.GetSandingsCommits(userId, ct);

            return Ok(result);
        }

        [HttpGet("{projectId:guid}")]
        public async Task<IActionResult> GetProjectsCommit([FromRoute] Guid projectId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _commitrService.GetProjectCommits(userId, projectId, ct);

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCommit(Guid projectId, [FromBody] SandCommitRequest sandCommitRequest, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _commitrService.CreateCommit(userId, projectId, sandCommitRequest, ct);

            return Ok(result);
        }

        [HttpGet("commits/{commitId:guid}")]
        public async Task<IActionResult> GetCommit([FromRoute] Guid commitId, CancellationToken ct)
        {
            var userId = GetCurrentUserId();

            var result = await _commitrService.GetCommit(userId, commitId, ct);

            return Ok(result);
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
