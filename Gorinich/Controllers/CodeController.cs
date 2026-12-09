using Gorinich.DTO.ModelsDTO;
using Gorinich.Middleware.Exceptions;
using Gorinich.Services.CodeService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Gorinich.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CodeController : ControllerBase
    {
        private readonly ICodeService _codeService;

        public CodeController(ICodeService codeService)
        {
            _codeService = codeService;
        }

        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> CreateCode(CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();
            var codeId = await _codeService.CreateCode(currentUserId, ct);

            return Ok(codeId);
        }

        [HttpGet]
        [Authorize(Roles = "ADMIN")]
        public async Task<ActionResult<List<TesterCodeDTO>>> GetAllCodes(CancellationToken ct)
        {
            var codes = await _codeService.GetAllCode(ct);
            return Ok(codes);
        }

        [HttpDelete("{codeId:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> DeleteCode([FromRoute] Guid codeId, CancellationToken ct)
        {
            await _codeService.DeleteCode(codeId, ct);
            return NoContent();
        }

        [HttpPost("{codeId:guid}/use")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> UseCode([FromRoute] Guid codeId, CancellationToken ct)
        {
            var currentUserId = GetCurrentUserId();
            await _codeService.UseCode(currentUserId, codeId, ct);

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