using System;

namespace HabitTracker.API.Core.Entities
{
    // The figures a trading log starts from. One per user.
    public class QuotexAccount
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public decimal Invested { get; set; }
        public decimal StartingBalance { get; set; }
        public decimal DailyGoalPercent { get; set; } = 8;

        public User? User { get; set; }
    }

    public class QuotexEntry
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public DateOnly Date { get; set; }
        public string Type { get; set; } = string.Empty; // result (signed profit or loss) or deposit
        public decimal Amount { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User? User { get; set; }
    }
}
