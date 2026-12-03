using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HabitTracker.API.Features.Email
{
    public interface IEmailSender
    {
        bool IsConfigured { get; }
        Task SendAsync(string to, string subject, string text);
    }

    // Sends through Brevo's web API. Many hosts block SMTP, so plain HTTPS is used.
    public class BrevoEmailSender : IEmailSender
    {
        private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(30) };
        private readonly string? _apiKey;
        private readonly string? _from;
        private readonly ILogger<BrevoEmailSender> _logger;

        public BrevoEmailSender(IConfiguration configuration, ILogger<BrevoEmailSender> logger)
        {
            _apiKey = configuration["Email:BrevoApiKey"];
            _from = configuration["Email:From"];
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey) && !string.IsNullOrWhiteSpace(_from);

        public async Task SendAsync(string to, string subject, string text)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
            {
                Content = JsonContent.Create(new
                {
                    sender = new { email = _from, name = "Kaizen" },
                    to = new[] { new { email = to } },
                    subject,
                    textContent = text
                })
            };
            request.Headers.Add("api-key", _apiKey);

            using var response = await Client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Email could not be sent: {Status} {Body}", response.StatusCode, await response.Content.ReadAsStringAsync());
            }
        }
    }
}
