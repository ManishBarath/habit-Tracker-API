using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Core.Entities;
using HabitTracker.API.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Features.Tasks
{
    public record TaskDto(Guid Id, DateOnly Date, string Title, bool IsDone);

    public class TaskInput
    {
        public DateOnly Date { get; set; }

        [Required, MaxLength(300)]
        public string Title { get; set; } = string.Empty;

        public bool IsDone { get; set; }
    }

    public record GetTasksQuery(Guid UserId, DateOnly From, DateOnly To) : IRequest<List<TaskDto>>;
    public record CreateTaskCommand(Guid UserId, TaskInput Input) : IRequest<TaskDto>;
    public record UpdateTaskCommand(Guid UserId, Guid Id, TaskInput Input) : IRequest<bool>;
    public record DeleteTaskCommand(Guid UserId, Guid Id) : IRequest<bool>;

    public class TaskHandlers :
        IRequestHandler<GetTasksQuery, List<TaskDto>>,
        IRequestHandler<CreateTaskCommand, TaskDto>,
        IRequestHandler<UpdateTaskCommand, bool>,
        IRequestHandler<DeleteTaskCommand, bool>
    {
        private readonly AppDbContext _context;

        public TaskHandlers(AppDbContext context)
        {
            _context = context;
        }

        public Task<List<TaskDto>> Handle(GetTasksQuery request, CancellationToken cancellationToken) =>
            _context.Tasks
                .AsNoTracking()
                .Where(t => t.UserId == request.UserId && t.Date >= request.From && t.Date <= request.To)
                .OrderBy(t => t.Date).ThenBy(t => t.CreatedAt)
                .Select(t => new TaskDto(t.Id, t.Date, t.Title, t.IsDone))
                .ToListAsync(cancellationToken);

        public async Task<TaskDto> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
        {
            var task = new TaskItem
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Date = request.Input.Date,
                Title = request.Input.Title.Trim(),
                IsDone = request.Input.IsDone
            };
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync(cancellationToken);
            return new TaskDto(task.Id, task.Date, task.Title, task.IsDone);
        }

        public async Task<bool> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
        {
            var task = await Find(request.UserId, request.Id, cancellationToken);
            if (task == null) return false;

            task.Date = request.Input.Date;
            task.Title = request.Input.Title.Trim();
            task.IsDone = request.Input.IsDone;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
        {
            var task = await Find(request.UserId, request.Id, cancellationToken);
            if (task == null) return false;

            _context.Tasks.Remove(task);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private Task<TaskItem?> Find(Guid userId, Guid id, CancellationToken cancellationToken) =>
            _context.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken);
    }
}
