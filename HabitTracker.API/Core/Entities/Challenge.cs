using System;
using System.Collections.Generic;

namespace HabitTracker.API.Core.Entities
{
    public class Challenge
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public int DurationDays { get; set; }
        public int TargetDays { get; set; } // days that must be completed to succeed
        public DateOnly? AbandonedOn { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User? User { get; set; }
        public ICollection<ChallengeCheckin> Checkins { get; set; } = new List<ChallengeCheckin>();
    }

    // One row per completed day.
    public class ChallengeCheckin
    {
        public Guid Id { get; set; }
        public Guid ChallengeId { get; set; }
        public DateOnly Date { get; set; }

        public Challenge? Challenge { get; set; }
    }
}
