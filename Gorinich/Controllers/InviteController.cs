using Gorinich.Services.IviteService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gorinich.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class InviteController : ControllerBase
    {
        private IInviteService _inviteService;

        public InviteController(IInviteService inviteService)
        {
            _inviteService = inviteService;
        }

        [HttpGet("invites/{id:guid}")]
        public async Task<IActionResult> GetAllInvites(Guid id, CancellationToken ct = default )
        {
            var result = await _inviteService.GetAllInvites(id, ct);
            return Ok(result);
        }
    }
}
