using System;
using HabitTracker.API.Features.Authentication;
using System.Threading;
using System.Threading.Tasks;
using HabitTracker.API.Core.Entities;
using HabitTracker.API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity; // for PasswordHasher (makes it easy to hash without installing separate libraries)

namespace HabitTracker.API.Features.Authentication.Strategies
{
    public class EmailPasswordStrategy : IAuthenticationStrategy
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;

        private readonly JwtTokenService _tokens;

        public EmailPasswordStrategy(AppDbContext context, JwtTokenService tokens)
        {
            _tokens = tokens;
            _context = context;
            _passwordHasher = new PasswordHasher<User>();
        }

        public async Task<AuthResult> LoginAsync(AuthRequest request, CancellationToken cancellationToken)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

            if (user == null || string.IsNullOrEmpty(user.PasswordHash))
            {
                return new AuthResult { IsSuccess = false, ErrorMessage = "Invalid credentials." };
            }

            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return new AuthResult { IsSuccess = false, ErrorMessage = "Invalid credentials." };
            }

            return new AuthResult
            {
                IsSuccess = true,
                UserId = user.Id,
                Token = _tokens.CreateToken(user.Id, user.TokenVersion)
            };
        }

        public async Task<AuthResult> RegisterAsync(AuthRequest request, CancellationToken cancellationToken)
        {
            if (await _context.Users.AnyAsync(u => u.Email == request.Email, cancellationToken))
            {
                return new AuthResult { IsSuccess = false, ErrorMessage = "A user with this email already exists." };
            }

            var newUser = new User
            {
                Id = Guid.NewGuid(),
                Email = request.Email,
                ThemePreference = "light",
                Timezone = "UTC",
                CreatedAt = DateTime.UtcNow
            };

            newUser.PasswordHash = _passwordHasher.HashPassword(newUser, request.Password);

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync(cancellationToken);

            return new AuthResult
            {
                IsSuccess = true,
                UserId = newUser.Id,
                Token = _tokens.CreateToken(newUser.Id, newUser.TokenVersion)
            };
        }
    }
}