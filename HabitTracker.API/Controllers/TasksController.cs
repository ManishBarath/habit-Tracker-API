using System;
using System.Threading.Tasks;
using HabitTracker.API.Features.Authentication;
using HabitTracker.API.Features.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        private readonly IMediator _mediator;

        public TasksController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] DateOnly from, [FromQuery] DateOnly to) =>
            Ok(await _mediator.Send(new GetTasksQuery(User.GetUserId(), from, to)));

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TaskInput input) =>
            Ok(await _mediator.Send(new CreateTaskCommand(User.GetUserId(), input)));

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] TaskInput input) =>
            await _mediator.Send(new UpdateTaskCommand(User.GetUserId(), id, input)) ? NoContent() : NotFound();

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id) =>
            await _mediator.Send(new DeleteTaskCommand(User.GetUserId(), id)) ? NoContent() : NotFound();
    }
}
