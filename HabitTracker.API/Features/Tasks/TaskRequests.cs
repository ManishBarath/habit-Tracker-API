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
    public record TaskDto(Guid Id, DateOnly Date, string Title, bool IsDone, string Repeat);

    public class TaskInput
    {
        public Guid? Id { get; set; } // optional, chosen by the client when creating

        public DateOnly Date { get; set; }

        [Required, MaxLength(300)]
        public string Title { get; set; } = string.Empty;

        public bool IsDone { get; set; }

        [RegularExpression("daily|weekdays|weekly")]
        public string? Repeat { get; set; }

        // The caller's local date, so a late completion does not schedule the next one in the past.
        public DateOnly? Today { get; set; }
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
                .Select(t => new TaskDto(t.Id, t.Date, t.Title, t.IsDone, t.Repeat))
                .ToListAsync(cancellationToken);

        public async Task<TaskDto> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
        {
            if (request.Input.Id is { } wanted && await _context.Tasks.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == wanted && t.UserId == request.UserId, cancellationToken) is { } saved)
            {
                return new TaskDto(saved.Id, saved.Date, saved.Title, saved.IsDone, saved.Repeat);
            }

            var task = new TaskItem
            {
                Id = request.Input.Id ?? Guid.NewGuid(),
                UserId = request.UserId,
                Date = request.Input.Date,
                Title = request.Input.Title.Trim(),
                IsDone = request.Input.IsDone,
                Repeat = request.Input.Repeat ?? string.Empty,
                SeriesId = string.IsNullOrEmpty(request.Input.Repeat) ? null : Guid.NewGuid()
            };
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync(cancellationToken);
            return new TaskDto(task.Id, task.Date, task.Title, task.IsDone, task.Repeat);
        }

        public async Task<bool> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
        {
            var task = await Find(request.UserId, request.Id, cancellationToken);
            if (task == null) return false;

            var justCompleted = !task.IsDone && request.Input.IsDone;
            task.Date = request.Input.Date;
            task.Title = request.Input.Title.Trim();
            task.IsDone = request.Input.IsDone;
            task.Repeat = request.Input.Repeat ?? string.Empty;
            if (task.Repeat.Length > 0) task.SeriesId ??= Guid.NewGuid();
            if (justCompleted && task.Repeat.Length > 0) await ScheduleNext(task, request.Input.Today, cancellationToken);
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

        private async Task ScheduleNext(TaskItem task, DateOnly? today, CancellationToken cancellationToken)
        {
            // Re-ticking a task must not create a second copy of the next occurrence.
            var alreadyScheduled = await _context.Tasks.AnyAsync(
                t => t.SeriesId == task.SeriesId && t.Id != task.Id && (!t.IsDone || t.Date > task.Date),
                cancellationToken);
            if (alreadyScheduled) return;

            var next = Advance(task.Date, task.Repeat);
            while (today != null && next < today) next = Advance(next, task.Repeat);

            _context.Tasks.Add(new TaskItem
            {
                Id = Guid.NewGuid(),
                UserId = task.UserId,
                Date = next,
                Title = task.Title,
                Repeat = task.Repeat,
                SeriesId = task.SeriesId
            });
        }

        private static DateOnly Advance(DateOnly date, string repeat)
        {
            if (repeat == "weekly") return date.AddDays(7);
            var next = date.AddDays(1);
            while (repeat == "weekdays" && next.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) next = next.AddDays(1);
            return next;
        }

        private Task<TaskItem?> Find(Guid userId, Guid id, CancellationToken cancellationToken) =>
            _context.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken);
    }
}
