using System.ComponentModel.DataAnnotations;

namespace OrchardCore.Demo.ViewModels;

public class TodoViewModel
{
    public string TodoId { get; set; }

    [Required]
    public string Text { get; set; }

    [Required]
    public DateTime DueDate { get; set; }

    public bool IsCompleted { get; set; }
}
