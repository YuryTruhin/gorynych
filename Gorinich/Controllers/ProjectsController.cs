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
        private readonly IProjectService _projectService;

        public ProjectsController(IProjectService projectService)
        {
            _projectService = projectService;
        }

        [HttpGet("users/{targetUserId:guid}")]
        public async Task<IActionResult> GetUserProject([FromRoute] Guid targetUserId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            var currentUserRole = User.FindFirstValue(ClaimTypes.Role);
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
        public async Task<IActionResult> GetDetailProject([FromRoute] Guid targetUserId, [FromRoute] Guid targetProjectId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            var result = await _projectService.GetProjectDetail(currentUserId, targetUserId, targetProjectId, ct);

            return Ok(result);
        }


        [HttpPost]
        public async Task<IActionResult> CreateProject([FromBody] CreateProjectRequest projectRequest, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            var result = await _projectService.CreateProjectAsync(currentUserId, projectRequest, ct);

            return Ok(result);
        }

        [HttpDelete("{projectId:guid}")]
        public async Task<IActionResult> DeleteProject([FromRoute] Guid projectId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();

            await _projectService.DeleteProjeect(currentUserId, projectId, ct);

            return NoContent();
        }

        [HttpGet("user/{userid:guid}/project/{projectid:guid}/deleteFromProject")]
        public async Task<IActionResult> DeleteMemberFromProject([FromQuery] Guid userid, [FromQuery] Guid projectid, CancellationToken ct = default)
        {
            var currentId = GetCurrentUserId();

            await _projectService.DeleteUserFromProject(currentId, userid, projectid, ct);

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