using System;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Features.Habits.Commands
{
    public record SetHabitGoalCommand(Guid UserId, Guid HabitId, Guid? GoalId) : IRequest<bool>;

    public class SetHabitGoalCommandHandler : IRequestHandler<SetHabitGoalCommand, bool>
    {
        private readonly AppDbContext _context;

        public SetHabitGoalCommandHandler(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(SetHabitGoalCommand request, CancellationToken cancellationToken)
        {
            var habit = await _context.Habits.FirstOrDefaultAsync(
                h => h.Id == request.HabitId && h.UserId == request.UserId, cancellationToken);
            if (habit == null) return false;

            if (request.GoalId != null && !await _context.Goals.AnyAsync(
                    g => g.Id == request.GoalId && g.UserId == request.UserId, cancellationToken))
            {
                return false;
            }

            habit.GoalId = request.GoalId;
            habit.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
