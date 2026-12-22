using System.ComponentModel.DataAnnotations;
namespace DaftarMan.Models;
public class CalendarEvent
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
    [MaxLength(300)] public string Location { get; set; } = "";
    [MaxLength(450)] public string OwnerId { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool AllDay { get; set; }
    public bool IsPrivate { get; set; }
    public bool Completed { get; set; }
    [MaxLength(20)] public string Color { get; set; } = "green";
    public int Version { get; set; }
}
