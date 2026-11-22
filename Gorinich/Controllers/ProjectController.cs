using Gorinich.Middleware.Exceptions;
using Gorinich.Services.ProjectService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProjectController : ControllerBase
    {
        private IProjectService _projectService;

        public ProjectController(IProjectService projectService)
        {
            _projectService = projectService;
        }

        [HttpGet("users/{targetUserId:guid}")]
        public async Task<IActionResult> GetUserProject([FromRoute] Guid targetUserId, CancellationToken ct)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var currentUserId))
            {
                throw new UnauthorizedException("Некорректный токен: отсутствует ID пользователя");
            }

            var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
            if (string.IsNullOrEmpty(currentUserRole))
            {
                throw new UnauthorizedException("Некорректный токен: отсутствует роль пользователя");
            }

            var projects = await _projectService.GetUserProjectListAsync(
                currentUserId,
                targetUserId,
                currentUserRole,
                ct);

            return Ok(projects);
        }

        [HttpGet]
        public async Task<IActionResult> GetSandingProjects(CancellationToken ct)
        {
            var result = await _projectService.GetCheckProjectListAsync(ct);
            return Ok(result);
        }
    }
}
