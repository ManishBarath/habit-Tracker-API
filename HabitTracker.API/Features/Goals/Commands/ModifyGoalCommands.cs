using System;
using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Core.Entities;
using HabitTracker.API.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Features.Goals.Commands
{
    public class GoalInput
    {
        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? MotivationWhy { get; set; }

        [Required, RegularExpression("ShortTerm|MidTerm|LongTerm")]
        public string TermType { get; set; } = "ShortTerm";

        public DateTime? TargetDate { get; set; }

        [Required, RegularExpression("Active|Completed|Abandoned")]
        public string Status { get; set; } = "Active";
    }

    public record UpdateGoalCommand(Guid UserId, Guid Id, GoalInput Input) : IRequest<bool>;
    public record DeleteGoalCommand(Guid UserId, Guid Id) : IRequest<bool>;

    public class ModifyGoalHandlers :
        IRequestHandler<UpdateGoalCommand, bool>,
        IRequestHandler<DeleteGoalCommand, bool>
    {
        private readonly AppDbContext _context;

        public ModifyGoalHandlers(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(UpdateGoalCommand request, CancellationToken cancellationToken)
        {
            var goal = await Find(request.UserId, request.Id, cancellationToken);
            if (goal == null) return false;

            var input = request.Input;
            goal.Title = input.Title.Trim();
            goal.MotivationWhy = input.MotivationWhy;
            goal.TermType = input.TermType;
            goal.TargetDate = input.TargetDate?.ToUniversalTime();
            goal.Status = input.Status;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> Handle(DeleteGoalCommand request, CancellationToken cancellationToken)
        {
            var goal = await Find(request.UserId, request.Id, cancellationToken);
            if (goal == null) return false;

            _context.Goals.Remove(goal);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private Task<Goal?> Find(Guid userId, Guid id, CancellationToken cancellationToken) =>
            _context.Goals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId, cancellationToken);
    }
}
