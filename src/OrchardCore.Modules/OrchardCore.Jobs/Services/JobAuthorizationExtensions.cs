using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace OrchardCore.Jobs.Services;

internal static class JobAuthorizationExtensions
{
    /// <summary>
    /// Tells whether a user who manages the jobs may also run a job from the admin, schedule it, or run one of its
    /// runs again: the job may ask for a permission of its own, see <see cref="JobDescriptor.Permission"/>.
    /// </summary>
    public static async Task<bool> CanRunJobAsync(this IAuthorizationService authorizationService, ClaimsPrincipal user, JobDescriptor job)
    {
        return job is not null && (job.Permission is null || await authorizationService.AuthorizeAsync(user, job.Permission));
    }
}
