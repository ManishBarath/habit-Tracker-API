using System;
using System.Security.Claims;

namespace HabitTracker.API.Features.Authentication
{
    public static class CurrentUser
    {
        // The user id always comes from the validated token, never from the request.
        public static Guid GetUserId(this ClaimsPrincipal principal) =>
            Guid.Parse(principal.FindFirstValue("sub")!);
    }
}
