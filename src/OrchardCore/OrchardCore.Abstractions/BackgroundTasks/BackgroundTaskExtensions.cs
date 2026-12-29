using System.Reflection;
using System.Text;
using OrchardCore.Localization;

namespace OrchardCore.BackgroundTasks;

public static class BackgroundTaskExtensions
{
    private static readonly string[] _typeNameSuffixes = ["BackgroundTask", "Task"];

    private static readonly MethodInfo _getDeclaredTitleMethod = typeof(BackgroundTaskExtensions)
        .GetMethod(nameof(GetDeclaredTitle), BindingFlags.NonPublic | BindingFlags.Static);

    public static BackgroundTaskSettings GetDefaultSettings(this IBackgroundTask task)
    {
        var technicalName = task.GetTaskName();
        var title = task.GetTitle()?.Value;

        var attribute = task.GetType().GetCustomAttribute<BackgroundTaskAttribute>();
        if (attribute != null)
        {
            return new BackgroundTaskSettings
            {
                Name = technicalName,
                Title = title ?? (!string.IsNullOrWhiteSpace(attribute.Title) ? attribute.Title : GetTitleFromTypeName(task.GetType().Name)),
                Enable = attribute.Enable,
                Schedule = attribute.Schedule,
                Description = attribute.Description,
                LockTimeout = attribute.LockTimeout,
                LockExpiration = attribute.LockExpiration,
                UsePipeline = attribute.UsePipeline,
            };
        }

        return new BackgroundTaskSettings()
        {
            Name = technicalName,
            Title = title ?? GetTitleFromTypeName(task.GetType().Name),
        };
    }

    /// <summary>
    /// Tells whether a task is required by its feature, so its settings can't be changed, see
    /// <see cref="BackgroundTaskAttribute.IsRequired"/>.
    /// </summary>
    public static bool IsRequired(this IBackgroundTask task)
    {
        return task.GetType().GetCustomAttribute<BackgroundTaskAttribute>()?.IsRequired == true;
    }

    public static IBackgroundTask GetTaskByName(this IEnumerable<IBackgroundTask> tasks, string name)
        => tasks.LastOrDefault(task => task.GetTaskName() == name);

    public static string GetTaskName(this IBackgroundTask task) => task.GetType().FullName;

    /// <summary>
    /// Gets the untranslated <see cref="IBackgroundTask.Title"/> declared by the type of a task.
    /// </summary>
    /// <param name="task">The background task.</param>
    /// <returns>The title to translate, or <see langword="null"/> when the type of the task doesn't declare one.</returns>
    public static LocalizationSource GetTitle(this IBackgroundTask task)
    {
        ArgumentNullException.ThrowIfNull(task);

        // A static member can only be read from a type parameter, and the type of the task is only known at runtime.
        return _getDeclaredTitleMethod
            .MakeGenericMethod(task.GetType())
            .CreateDelegate<Func<LocalizationSource>>()
            .Invoke();
    }

    private static LocalizationSource GetDeclaredTitle<TTask>() where TTask : IBackgroundTask
        => TTask.Title;

    /// <summary>
    /// Builds a readable title from the name of a task type that doesn't define one, for instance
    /// 'Chunk File Upload' from 'ChunkFileUploadBackgroundTask'.
    /// </summary>
    internal static string GetTitleFromTypeName(string typeName)
    {
        var name = typeName;
        foreach (var suffix in _typeNameSuffixes)
        {
            if (name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal))
            {
                name = name[..^suffix.Length];
                break;
            }
        }

        var builder = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var current = name[i];

            // Insert a space before an upper case letter starting a word, keeping acronyms together.
            if (i > 0 && char.IsUpper(current) &&
                (!char.IsUpper(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
            {
                builder.Append(' ');
            }

            builder.Append(current);
        }

        return builder.ToString();
    }
}
