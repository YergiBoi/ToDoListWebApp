using System.ComponentModel.DataAnnotations;
using ToDoListWebApp.Models.Enums;
namespace ToDoListWebApp.Models;

public class TaskItem
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Due date is required.")]
    [DataType(DataType.Date)]
    public DateTime DueDate { get; set; }

    public ItemStatus Status { get; set; } = ItemStatus.Pending;

    public bool IsDelete { get; set; }

    public string? FilePath { get; set; }
}
