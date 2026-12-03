using System;

namespace HabitTracker.API.Core.Entities
{
    // A one-off thing planned for a specific day. Not a habit.
    public class TaskItem
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public DateOnly Date { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsDone { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User? User { get; set; }
    }
}
