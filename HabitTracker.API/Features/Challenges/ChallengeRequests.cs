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

namespace HabitTracker.API.Features.Challenges
{
    public record ChallengeDto(
        Guid Id, string Name, string Description, DateOnly StartDate, int DurationDays,
        int TargetDays, DateOnly? AbandonedOn, List<DateOnly> CompletedDates);

    public class ChallengeInput : IValidatableObject
    {
        public Guid? Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        [Range(1, 3650)]
        public int DurationDays { get; set; }

        [Range(1, 3650)]
        public int TargetDays { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (TargetDays > DurationDays)
            {
                yield return new ValidationResult("Target days cannot exceed the duration.", new[] { nameof(TargetDays) });
            }
        }
    }

    public record GetChallengesQuery(Guid UserId) : IRequest<List<ChallengeDto>>;
    public record CreateChallengeCommand(Guid UserId, ChallengeInput Input) : IRequest<Guid>;
    public record SetCheckinCommand(Guid UserId, Guid ChallengeId, DateOnly Date, bool Done) : IRequest<bool>;
    public record AbandonChallengeCommand(Guid UserId, Guid Id, DateOnly Date) : IRequest<bool>;
    public record DeleteChallengeCommand(Guid UserId, Guid Id) : IRequest<bool>;

    public class ChallengeHandlers :
        IRequestHandler<GetChallengesQuery, List<ChallengeDto>>,
        IRequestHandler<CreateChallengeCommand, Guid>,
        IRequestHandler<SetCheckinCommand, bool>,
        IRequestHandler<AbandonChallengeCommand, bool>,
        IRequestHandler<DeleteChallengeCommand, bool>
    {
        private readonly AppDbContext _context;

        public ChallengeHandlers(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<ChallengeDto>> Handle(GetChallengesQuery request, CancellationToken cancellationToken)
        {
            var challenges = await _context.Challenges
                .AsNoTracking()
                .Include(c => c.Checkins)
                .Where(c => c.UserId == request.UserId)
                .OrderByDescending(c => c.StartDate)
                .ToListAsync(cancellationToken);

            return challenges.Select(c => new ChallengeDto(
                c.Id, c.Name, c.Description, c.StartDate, c.DurationDays, c.TargetDays, c.AbandonedOn,
                c.Checkins.Select(x => x.Date).OrderBy(d => d).ToList())).ToList();
        }

        public async Task<Guid> Handle(CreateChallengeCommand request, CancellationToken cancellationToken)
        {
            var input = request.Input;
            if (input.Id is { } wanted && await _context.Challenges.AnyAsync(c => c.Id == wanted && c.UserId == request.UserId, cancellationToken))
            {
                return wanted;
            }

            var challenge = new Challenge
            {
                Id = input.Id ?? Guid.NewGuid(),
                UserId = request.UserId,
                Name = input.Name.Trim(),
                Description = input.Description.Trim(),
                StartDate = input.StartDate,
                DurationDays = input.DurationDays,
                TargetDays = input.TargetDays
            };
            _context.Challenges.Add(challenge);
            await _context.SaveChangesAsync(cancellationToken);
            return challenge.Id;
        }

        public async Task<bool> Handle(SetCheckinCommand request, CancellationToken cancellationToken)
        {
            var challenge = await Find(request.UserId, request.ChallengeId, cancellationToken);
            if (challenge == null) return false;

            var offset = request.Date.DayNumber - challenge.StartDate.DayNumber;
            if (offset < 0 || offset >= challenge.DurationDays) return false;

            var existing = await _context.ChallengeCheckins.FirstOrDefaultAsync(
                x => x.ChallengeId == challenge.Id && x.Date == request.Date, cancellationToken);

            if (request.Done && existing == null)
            {
                _context.ChallengeCheckins.Add(new ChallengeCheckin { Id = Guid.NewGuid(), ChallengeId = challenge.Id, Date = request.Date });
            }
            else if (!request.Done && existing != null)
            {
                _context.ChallengeCheckins.Remove(existing);
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> Handle(AbandonChallengeCommand request, CancellationToken cancellationToken)
        {
            var challenge = await Find(request.UserId, request.Id, cancellationToken);
            if (challenge == null) return false;

            challenge.AbandonedOn = request.Date;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> Handle(DeleteChallengeCommand request, CancellationToken cancellationToken)
        {
            var challenge = await Find(request.UserId, request.Id, cancellationToken);
            if (challenge == null) return false;

            _context.Challenges.Remove(challenge);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private Task<Challenge?> Find(Guid userId, Guid id, CancellationToken cancellationToken) =>
            _context.Challenges.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken);
    }
}
