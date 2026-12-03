using System;
using System.Threading.Tasks;
using HabitTracker.API.Features.Goals.Commands;
using HabitTracker.API.Features.Goals.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using HabitTracker.API.Features.Authentication;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GoalsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public GoalsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> CreateGoal([FromBody] CreateGoalCommand command)
        {
            command.UserId = User.GetUserId();
            var goalId = await _mediator.Send(command);
            return Ok(new { Id = goalId });
        }

        [HttpGet]
        public async Task<IActionResult> GetUserGoals()
        {
            var query = new GetUserGoalsQuery { UserId = User.GetUserId() };
            var goals = await _mediator.Send(query);
            return Ok(goals);
        }
    }
}
