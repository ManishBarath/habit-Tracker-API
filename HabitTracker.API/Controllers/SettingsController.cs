using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Core.Entities;
using HabitTracker.API.Features.Authentication;
using HabitTracker.API.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SettingsController : ControllerBase
    {
        private const string KeyPattern = @"^(habitOrder|notes:\d{4}-\d{2})$";

        private readonly AppDbContext _context;

        public SettingsController(AppDbContext context)
        {
            _context = context;
        }

        public class SettingInput
        {
            [MaxLength(20000)]
            public string? Value { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            return Ok(await _context.UserSettings
                .AsNoTracking()
                .Where(s => s.UserId == userId)
                .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken));
        }

        // An empty value removes the setting.
        [HttpPut("{key}")]
        public async Task<IActionResult> Put(
            [RegularExpression(KeyPattern)] string key, [FromBody] SettingInput input, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var setting = await _context.UserSettings
                .FirstOrDefaultAsync(s => s.UserId == userId && s.Key == key, cancellationToken);
            if (string.IsNullOrEmpty(input.Value))
            {
                if (setting != null) _context.UserSettings.Remove(setting);
            }
            else if (setting == null)
            {
                _context.UserSettings.Add(new UserSetting { Id = Guid.NewGuid(), UserId = userId, Key = key, Value = input.Value });
            }
            else
            {
                setting.Value = input.Value;
            }
            await _context.SaveChangesAsync(cancellationToken);
            return NoContent();
        }
    }
}
