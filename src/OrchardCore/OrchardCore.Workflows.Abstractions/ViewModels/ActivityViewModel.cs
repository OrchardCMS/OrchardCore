using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.Workflows.Activities;

namespace OrchardCore.Workflows.ViewModels;

public class ActivityViewModel<TActivity> where TActivity : IActivity
{
    public ActivityViewModel()
    {
    }

    public ActivityViewModel(TActivity activity)
    {
        Activity = activity;
    }

    [BindNever]
    public TActivity Activity { get; set; }
}
