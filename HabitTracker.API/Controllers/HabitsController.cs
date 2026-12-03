using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using HabitTracker.API.Features.Habits.Commands;
using HabitTracker.API.Features.Habits.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using HabitTracker.API.Features.Authentication;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HabitsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public HabitsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> CreateHabit([FromBody] CreateHabitCommand command)
        {
            command.UserId = User.GetUserId();
            var habitId = await _mediator.Send(command);
            if (habitId == null) return NotFound();
            return Ok(new { Id = habitId });
        }

        [HttpGet]
        public async Task<IActionResult> GetUserHabits()
        {
            var query = new GetUserHabitsQuery { UserId = User.GetUserId() };
            var habits = await _mediator.Send(query);
            return Ok(habits);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateHabit(Guid id, [FromBody] UpdateHabitCommand command)
        {
            if (id != command.Id) return BadRequest();
            command.UserId = User.GetUserId();
            var result = await _mediator.Send(command);
            if (!result) return NotFound();
            return NoContent();
        }

        public record GoalLink(Guid? GoalId);

        [HttpPut("{id}/goal")]
        public async Task<IActionResult> SetGoal(Guid id, [FromBody] GoalLink link) =>
            await _mediator.Send(new SetHabitGoalCommand(User.GetUserId(), id, link.GoalId)) ? NoContent() : NotFound();

        public class ReminderInput
        {
            [Range(0, 1439)]
            public int? Minutes { get; set; }
        }

        [HttpPut("{id}/reminder")]
        public async Task<IActionResult> SetReminder(Guid id, [FromBody] ReminderInput input) =>
            await _mediator.Send(new SetHabitReminderCommand(User.GetUserId(), id, input.Minutes)) ? NoContent() : NotFound();

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHabit(Guid id)
        {
            var result = await _mediator.Send(new DeleteHabitCommand { Id = id, UserId = User.GetUserId() });
            if (!result) return NotFound();
            return NoContent();
        }
    }
}
