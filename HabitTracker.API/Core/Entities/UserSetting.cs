using System;

namespace HabitTracker.API.Core.Entities
{
    // Small per-user preferences that the web and mobile apps share, such as habit order.
    public class UserSetting
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;

        public User? User { get; set; }
    }
}
