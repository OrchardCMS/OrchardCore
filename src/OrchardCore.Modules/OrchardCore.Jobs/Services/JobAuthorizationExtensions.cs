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
        return job is not null && await authorizationService.CanManageJobAsync(user, job);
    }

    /// <summary>
    /// Tells whether a user who manages the jobs may also manage the schedules and the runs of a job, and read the
    /// parameters, the result and the log of its runs. Those of a job that is not available anymore, whose permission
    /// is not known, only need the permission to manage the jobs.
    /// </summary>
    public static async Task<bool> CanManageJobAsync(this IAuthorizationService authorizationService, ClaimsPrincipal user, JobDescriptor job)
    {
        return job?.Permission is null || await authorizationService.AuthorizeAsync(user, job.Permission);
    }
}
