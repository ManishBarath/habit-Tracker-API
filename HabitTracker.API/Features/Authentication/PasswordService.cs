using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Core.Entities;
using HabitTracker.API.Features.Email;
using HabitTracker.API.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HabitTracker.API.Features.Authentication
{
    public class PasswordService
    {
        private static readonly TimeSpan LinkLifetime = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(2);

        private readonly AppDbContext _context;
        private readonly IEmailSender _email;
        private readonly JwtTokenService _tokens;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PasswordService> _logger;
        private readonly PasswordHasher<User> _hasher = new();

        public PasswordService(AppDbContext context, IEmailSender email, JwtTokenService tokens,
            IConfiguration configuration, ILogger<PasswordService> logger)
        {
            _context = context;
            _email = email;
            _tokens = tokens;
            _configuration = configuration;
            _logger = logger;
        }

        public bool CanSendEmail => _email.IsConfigured;

        // Behaves the same whether or not the account exists, so addresses cannot be discovered.
        public async Task RequestResetAsync(string email, CancellationToken cancellationToken)
        {
            var wanted = email.Trim().ToLower();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == wanted, cancellationToken);
            if (user == null || user.PasswordResetRequested > DateTime.UtcNow - Cooldown) return;

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            user.PasswordResetTokenHash = Hash(token);
            user.PasswordResetExpires = DateTime.UtcNow + LinkLifetime;
            user.PasswordResetRequested = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            // The link always points at the configured site, never at anything taken from the request.
            // The token sits after '#', so it is not sent to the web server or kept in its logs.
            var link = $"{_configuration["App:WebUrl"]!.TrimEnd('/')}/reset#{token}";
            var to = user.Email;
            _ = Task.Run(async () =>
            {
                try
                {
                    await _email.SendAsync(to, "Reset your Kaizen password",
                        $"Open this link to choose a new password. It works once and expires in 30 minutes.\n\n{link}\n\nIf you did not ask for this, ignore this email.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Password reset email failed");
                }
            }, CancellationToken.None);
        }

        public async Task<bool> ResetAsync(string token, string password, CancellationToken cancellationToken)
        {
            var hash = Hash(token);
            var user = await _context.Users.FirstOrDefaultAsync(
                u => u.PasswordResetTokenHash == hash && u.PasswordResetExpires > DateTime.UtcNow, cancellationToken);
            if (user == null) return false;

            SetPassword(user, password);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        // Returns a fresh token, or null when the current password is wrong.
        public async Task<string?> ChangeAsync(Guid userId, string? current, string password, CancellationToken cancellationToken)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user == null) return null;
            // Accounts created through Google have no password yet and may set one.
            if (!string.IsNullOrEmpty(user.PasswordHash) &&
                _hasher.VerifyHashedPassword(user, user.PasswordHash, current ?? string.Empty) == PasswordVerificationResult.Failed)
            {
                return null;
            }

            SetPassword(user, password);
            await _context.SaveChangesAsync(cancellationToken);
            return _tokens.CreateToken(user.Id, user.TokenVersion);
        }

        private void SetPassword(User user, string password)
        {
            user.PasswordHash = _hasher.HashPassword(user, password);
            user.PasswordResetTokenHash = null;
            user.PasswordResetExpires = null;
            user.TokenVersion++; // signs out every other device
        }

        private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
