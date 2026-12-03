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

namespace HabitTracker.API.Features.Quotex
{
    public record QuotexAccountDto(decimal Invested, decimal StartingBalance, decimal DailyGoalPercent);
    public record QuotexEntryDto(Guid Id, DateOnly Date, string Type, decimal Amount);
    public record QuotexDto(QuotexAccountDto? Account, List<QuotexEntryDto> Entries);

    public class QuotexAccountInput
    {
        [Range(0, 1_000_000_000_000)]
        public decimal Invested { get; set; }

        [Range(0, 1_000_000_000_000)]
        public decimal StartingBalance { get; set; }
    }

    public class QuotexGoalInput
    {
        [Range(0.1, 100)]
        public decimal Percent { get; set; }
    }

    public class QuotexEntryInput
    {
        public Guid? Id { get; set; }

        public DateOnly Date { get; set; }

        [Required, RegularExpression("result|deposit")]
        public string Type { get; set; } = string.Empty;

        [Range(-1_000_000_000_000, 1_000_000_000_000)]
        public decimal Amount { get; set; }
    }

    public record GetQuotexQuery(Guid UserId) : IRequest<QuotexDto>;
    public record SaveQuotexAccountCommand(Guid UserId, QuotexAccountInput Input) : IRequest;
    public record SetQuotexGoalCommand(Guid UserId, decimal Percent) : IRequest<bool>;
    // Returns an error message, or null when the entry was saved.
    public record AddQuotexEntryCommand(Guid UserId, QuotexEntryInput Input) : IRequest<string?>;
    public record DeleteQuotexEntryCommand(Guid UserId, Guid Id) : IRequest<bool>;

    public class QuotexHandlers :
        IRequestHandler<GetQuotexQuery, QuotexDto>,
        IRequestHandler<SaveQuotexAccountCommand>,
        IRequestHandler<SetQuotexGoalCommand, bool>,
        IRequestHandler<AddQuotexEntryCommand, string?>,
        IRequestHandler<DeleteQuotexEntryCommand, bool>
    {
        private readonly AppDbContext _context;

        public QuotexHandlers(AppDbContext context)
        {
            _context = context;
        }

        public async Task<QuotexDto> Handle(GetQuotexQuery request, CancellationToken cancellationToken)
        {
            var account = await _context.QuotexAccounts
                .AsNoTracking()
                .Where(a => a.UserId == request.UserId)
                .Select(a => new QuotexAccountDto(a.Invested, a.StartingBalance, a.DailyGoalPercent))
                .FirstOrDefaultAsync(cancellationToken);
            var entries = await _context.QuotexEntries
                .AsNoTracking()
                .Where(e => e.UserId == request.UserId)
                .OrderBy(e => e.Date).ThenBy(e => e.CreatedAt)
                .Select(e => new QuotexEntryDto(e.Id, e.Date, e.Type, e.Amount))
                .ToListAsync(cancellationToken);
            return new QuotexDto(account, entries);
        }

        public async Task Handle(SaveQuotexAccountCommand request, CancellationToken cancellationToken)
        {
            var account = await Account(request.UserId, cancellationToken);
            if (account == null)
            {
                account = new QuotexAccount { Id = Guid.NewGuid(), UserId = request.UserId };
                _context.QuotexAccounts.Add(account);
            }
            account.Invested = request.Input.Invested;
            account.StartingBalance = request.Input.StartingBalance;
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> Handle(SetQuotexGoalCommand request, CancellationToken cancellationToken)
        {
            var account = await Account(request.UserId, cancellationToken);
            if (account == null) return false;

            account.DailyGoalPercent = request.Percent;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<string?> Handle(AddQuotexEntryCommand request, CancellationToken cancellationToken)
        {
            var input = request.Input;
            var account = await Account(request.UserId, cancellationToken);
            if (account == null) return "Set the starting figures first.";
            // A replayed entry must never be counted twice.
            if (input.Id is { } wanted && await _context.QuotexEntries.AnyAsync(e => e.Id == wanted && e.UserId == request.UserId, cancellationToken))
            {
                return null;
            }
            if (input.Amount == 0) return "Enter an amount.";
            if (input.Type == "deposit" && input.Amount < 0) return "A deposit must be positive.";

            var moved = await _context.QuotexEntries
                .Where(e => e.UserId == request.UserId)
                .SumAsync(e => e.Amount, cancellationToken);
            if (account.StartingBalance + moved + input.Amount < 0) return "The loss is larger than the balance.";

            _context.QuotexEntries.Add(new QuotexEntry
            {
                Id = input.Id ?? Guid.NewGuid(),
                UserId = request.UserId,
                Date = input.Date,
                Type = input.Type,
                Amount = input.Amount
            });
            await _context.SaveChangesAsync(cancellationToken);
            return null;
        }

        public async Task<bool> Handle(DeleteQuotexEntryCommand request, CancellationToken cancellationToken)
        {
            var entry = await _context.QuotexEntries
                .FirstOrDefaultAsync(e => e.Id == request.Id && e.UserId == request.UserId, cancellationToken);
            if (entry == null) return false;

            _context.QuotexEntries.Remove(entry);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private Task<QuotexAccount?> Account(Guid userId, CancellationToken cancellationToken) =>
            _context.QuotexAccounts.FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
    }
}
