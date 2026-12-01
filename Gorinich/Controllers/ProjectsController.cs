using Gorinich.Data;
using Gorinich.DTO.Request;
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
    public class ProjectsController : ControllerBase
    {
        private IProjectService _projectService;

        public ProjectsController(IProjectService projectService)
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

        [HttpGet("users/{targetUserId:guid}/projects/{targetProjectId:guid}")]
        public async Task<IActionResult> GetDetailProject([FromRoute] Guid targetUserId, [FromRoute] Guid targetProjectId, CancellationToken ct = default)
        {
            var currentUserIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(currentUserIdClaim, out var currentUserId))
            {
                throw new UnauthorizedException("Некорректный токен: не удалось определить ID пользователя");
            }


            var result = await _projectService.GetProjectDetail(currentUserId, targetUserId, targetProjectId, ct);

            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetSandingProjects(CancellationToken ct)
        {
            bool hasAccess = User.IsInRole(nameof(UserRole.ADMIN)) || User.IsInRole(nameof(UserRole.TESTER));

            if (!hasAccess)
            {
                throw new ForbiddenException("У вас нет прав для просмотра этого списка");
            }

            var result = await _projectService.GetCommitsListAsync(ct);
            return Ok(result);
        }

        [HttpGet(("{commitId:guid}"))]
        public async Task<IActionResult> GetSandingProject([FromRoute] Guid commitId, CancellationToken ct = default)
        {

            bool hasAccess = User.IsInRole(nameof(UserRole.ADMIN)) || User.IsInRole(nameof(UserRole.TESTER));

            if (!hasAccess)
            {
                throw new ForbiddenException("У вас нет прав для просмотра этого списка");
            }

            var result = _projectService.GetCommitDatail(commitId, ct);

            return Ok(result);

        }

        [HttpPost]
        public async Task<IActionResult> CreateProject(CreateProjectRequest projectRequest, CancellationToken ct)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var currentUserId))
            {
                throw new UnauthorizedException("Некорректный токен: отсутствует ID пользователя");
            }

            var result = await _projectService.CreateProjectAsync(currentUserId, projectRequest, ct);

            return Ok(result);
        }
    }
}
