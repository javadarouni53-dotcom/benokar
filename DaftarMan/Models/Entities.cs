using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DaftarMan.Models;
public class Person : IdentityUser
{
    [Required, MaxLength(100)] public string DisplayName { get; set; } = "";
    [MaxLength(100)] public string Department { get; set; } = "";
    public string? ManagerId { get; set; }
}
public enum WorkStatus { Assigned, InProgress, Review, Completed }
public class WorkItem
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(8000)] public string Description { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string AssigneeId { get; set; } = "";
    public string HolderId { get; set; } = "";
    public bool IsPrivate { get; set; }
    public int? ParentId { get; set; }
    public int Priority { get; set; } = 2;
    public DateTime DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public WorkStatus Status { get; set; }
    public int Version { get; set; }
    public int? Quality { get; set; }
    public List<WorkEvent> Events { get; set; } = [];
    public List<WorkStage> Stages { get; set; } = [];
    public List<WorkFile> Files { get; set; } = [];
}
public class WorkStage
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public string PersonId { get; set; } = "";
    public string Kind { get; set; } = "اجرا";
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
}
public class WorkEvent
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public string ActorId { get; set; } = "";
    public string Action { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
    public int Minutes { get; set; }
}
public class WorkFile
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public string Name { get; set; } = "";
    public string StoredName { get; set; } = "";
}
public class Referral
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public string FromId { get; set; } = "";
    public string ToId { get; set; } = "";
    public bool Pending { get; set; } = true;
}
