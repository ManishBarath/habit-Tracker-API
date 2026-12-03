using System;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Core.Entities;
using HabitTracker.API.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Features.Habits.Commands
{
    public class CreateHabitCommand : IRequest<Guid?>
    {
        public Guid? Id { get; set; }
        public Guid UserId { get; set; }
        public Guid? GoalId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = "Positive";
        public string Frequency { get; set; } = "Daily";

        [Range(0, 1439)]
        public int? ReminderMinutes { get; set; }
    }

    public class CreateHabitCommandHandler : IRequestHandler<CreateHabitCommand, Guid?>
    {
        private readonly AppDbContext _context;

        public CreateHabitCommandHandler(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Guid?> Handle(CreateHabitCommand request, CancellationToken cancellationToken)
        {
            if (request.GoalId != null && !await _context.Goals.AnyAsync(
                    g => g.Id == request.GoalId && g.UserId == request.UserId, cancellationToken))
            {
                return null;
            }

            if (request.Id is { } wanted && await _context.Habits.AnyAsync(x => x.Id == wanted && x.UserId == request.UserId, cancellationToken))
            {
                return wanted;
            }

            var habit = new Habit
            {
                Id = request.Id ?? Guid.NewGuid(),
                UserId = request.UserId,
                GoalId = request.GoalId,
                Name = request.Name,
                Description = request.Description,
                Type = request.Type,
                Frequency = request.Frequency,
                ReminderMinutes = request.ReminderMinutes,
                CreatedAt = DateTime.UtcNow,
                CurrentStreak = 0,
                LongestStreak = 0
            };

            _context.Habits.Add(habit);
            await _context.SaveChangesAsync(cancellationToken);

            return habit.Id;
        }
    }
}
