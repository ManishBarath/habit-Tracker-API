using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Features.Authentication;
using HabitTracker.API.Features.Authentication.Commands;
using HabitTracker.API.Features.Authentication.Strategies;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AuthController(IMediator mediator)
        {
            _mediator = mediator;
        }

        public class ForgotInput
        {
            [Required, EmailAddress, MaxLength(320)]
            public string Email { get; set; } = string.Empty;
        }

        public class ResetInput
        {
            [Required, MaxLength(200)]
            public string Token { get; set; } = string.Empty;

            [Required, MinLength(8), MaxLength(200)]
            public string Password { get; set; } = string.Empty;
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
            [FromBody] ForgotInput input, [FromServices] PasswordService passwords, CancellationToken cancellationToken)
        {
            if (!passwords.CanSendEmail)
            {
                return StatusCode(503, new { error = "Password reset email is not set up on the server yet." });
            }

            await passwords.RequestResetAsync(input.Email, cancellationToken);
            return NoContent();
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            [FromBody] ResetInput input, [FromServices] PasswordService passwords, CancellationToken cancellationToken) =>
            await passwords.ResetAsync(input.Token, input.Password, cancellationToken)
                ? NoContent()
                : BadRequest(new { error = "This link is no longer valid. Ask for a new one." });

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginUserCommand command)
        {
            var result = await _mediator.Send(command);

            if (!result.IsSuccess)
            {
                return BadRequest(new { Error = result.ErrorMessage });
            }

            return Ok(result);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterUserCommand command)
        {
            var result = await _mediator.Send(command);

            if (!result.IsSuccess)
            {
                return BadRequest(new { Error = result.ErrorMessage });
            }

            return Ok(result);
        }
    }
}
