using System;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Features.Habits.Commands
{
    public record SetHabitReminderCommand(Guid UserId, Guid HabitId, int? Minutes) : IRequest<bool>;

    public class SetHabitReminderCommandHandler : IRequestHandler<SetHabitReminderCommand, bool>
    {
        private readonly AppDbContext _context;

        public SetHabitReminderCommandHandler(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(SetHabitReminderCommand request, CancellationToken cancellationToken)
        {
            var habit = await _context.Habits.FirstOrDefaultAsync(
                h => h.Id == request.HabitId && h.UserId == request.UserId, cancellationToken);
            if (habit == null) return false;

            habit.ReminderMinutes = request.Minutes;
            habit.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
