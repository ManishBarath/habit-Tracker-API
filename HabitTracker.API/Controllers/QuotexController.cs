using System;
using System.Threading.Tasks;
using HabitTracker.API.Features.Authentication;
using HabitTracker.API.Features.Quotex;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QuotexController : ControllerBase
    {
        private readonly IMediator _mediator;

        public QuotexController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> Get() => Ok(await _mediator.Send(new GetQuotexQuery(User.GetUserId())));

        [HttpPut("account")]
        public async Task<IActionResult> SaveAccount([FromBody] QuotexAccountInput input)
        {
            await _mediator.Send(new SaveQuotexAccountCommand(User.GetUserId(), input));
            return NoContent();
        }

        [HttpPut("goal")]
        public async Task<IActionResult> SetGoal([FromBody] QuotexGoalInput input) =>
            await _mediator.Send(new SetQuotexGoalCommand(User.GetUserId(), input.Percent)) ? NoContent() : NotFound();

        [HttpPost("entries")]
        public async Task<IActionResult> AddEntry([FromBody] QuotexEntryInput input)
        {
            var error = await _mediator.Send(new AddQuotexEntryCommand(User.GetUserId(), input));
            return error == null ? NoContent() : BadRequest(new { error });
        }

        [HttpDelete("entries/{id}")]
        public async Task<IActionResult> DeleteEntry(Guid id) =>
            await _mediator.Send(new DeleteQuotexEntryCommand(User.GetUserId(), id)) ? NoContent() : NotFound();
    }
}
