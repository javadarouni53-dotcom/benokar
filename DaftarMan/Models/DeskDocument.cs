using System.ComponentModel.DataAnnotations;
namespace DaftarMan.Models;
public class DeskDocument
{
 [Key,MaxLength(450)] public string OwnerId {get;set;}="";
 public string Json {get;set;}="{}";
 public int Version {get;set;}
 public DateTime UpdatedAt {get;set;}
}
public class DeskFile
{
 [Key,MaxLength(32)] public string Id {get;set;}="";
 [MaxLength(450)] public string OwnerId {get;set;}="";
 [MaxLength(255)] public string Name {get;set;}="";
 public long Size {get;set;}
}
