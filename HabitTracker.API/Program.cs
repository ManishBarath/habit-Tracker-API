using HabitTracker.API.Features.Authentication;
using HabitTracker.API.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register the DbContext (PostgreSQL)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// Register Strategy Components for DI
builder.Services.AddScoped<HabitTracker.API.Features.Authentication.Strategies.EmailPasswordStrategy>();
builder.Services.AddScoped<HabitTracker.API.Features.Authentication.Strategies.GoogleOAuthStrategy>();
builder.Services.AddScoped<HabitTracker.API.Features.Authentication.Strategies.AuthStrategyFactory>();

// Token authentication. Fails at startup if the signing key or Google client id is missing.
var signingKey = JwtTokenService.CreateKey(builder.Configuration);
if (string.IsNullOrWhiteSpace(builder.Configuration["Google:ClientId"]))
{
    throw new InvalidOperationException("Google:ClientId must be set.");
}

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<HabitTracker.API.Features.Email.IEmailSender, HabitTracker.API.Features.Email.BrevoEmailSender>();
builder.Services.AddScoped<PasswordService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = JwtTokenService.Issuer,
            ValidAudience = JwtTokenService.Audience,
            IssuerSigningKey = signingKey
        };
        options.Events = new JwtBearerEvents
        {
            // A password change makes every earlier token invalid.
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var userId = context.Principal!.GetUserId();
                var version = int.TryParse(context.Principal!.FindFirst("ver")?.Value, out var v) ? v : 0;
                if (!await db.Users.AnyAsync(u => u.Id == userId && u.TokenVersion == version))
                {
                    context.Fail("This session has ended.");
                }
            }
        };
    });
builder.Services.AddAuthorization();

// Register Health Checks
builder.Services.AddHealthChecks();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();

app.UseCors("AllowFrontend");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Every controller requires a signed-in user unless marked [AllowAnonymous].
app.MapControllers().RequireAuthorization();

// Map Health Check Endpoint
app.MapHealthChecks("/api/health");

app.Run();
