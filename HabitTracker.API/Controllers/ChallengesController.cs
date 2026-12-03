using System;
using System.Threading.Tasks;
using HabitTracker.API.Features.Authentication;
using HabitTracker.API.Features.Challenges;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChallengesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public ChallengesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> Get() =>
            Ok(await _mediator.Send(new GetChallengesQuery(User.GetUserId())));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ChallengeInput input) =>
            Ok(new { Id = await _mediator.Send(new CreateChallengeCommand(User.GetUserId(), input)) });

        [HttpPut("{id}/checkins/{date}")]
        public async Task<IActionResult> CheckIn(Guid id, DateOnly date) =>
            await _mediator.Send(new SetCheckinCommand(User.GetUserId(), id, date, true)) ? NoContent() : NotFound();

        [HttpDelete("{id}/checkins/{date}")]
        public async Task<IActionResult> UndoCheckIn(Guid id, DateOnly date) =>
            await _mediator.Send(new SetCheckinCommand(User.GetUserId(), id, date, false)) ? NoContent() : NotFound();

        [HttpPost("{id}/abandon/{date}")]
        public async Task<IActionResult> Abandon(Guid id, DateOnly date) =>
            await _mediator.Send(new AbandonChallengeCommand(User.GetUserId(), id, date)) ? NoContent() : NotFound();

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id) =>
            await _mediator.Send(new DeleteChallengeCommand(User.GetUserId(), id)) ? NoContent() : NotFound();
    }
}
