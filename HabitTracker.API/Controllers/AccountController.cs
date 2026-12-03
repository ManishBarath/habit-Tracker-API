using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Features.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly PasswordService _passwords;

        public AccountController(PasswordService passwords)
        {
            _passwords = passwords;
        }

        public class ChangePasswordInput
        {
            public string? CurrentPassword { get; set; }

            [Required, MinLength(8), MaxLength(200)]
            public string NewPassword { get; set; } = string.Empty;
        }

        [HttpPost("password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordInput input, CancellationToken cancellationToken)
        {
            var token = await _passwords.ChangeAsync(User.GetUserId(), input.CurrentPassword, input.NewPassword, cancellationToken);
            return token == null ? BadRequest(new { error = "The current password is not correct." }) : Ok(new { token });
        }
    }
}
