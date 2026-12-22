using System.ComponentModel.DataAnnotations;
namespace DaftarMan.Models;
public class ActivityDetail
{
 [Key] public int WorkItemId {get;set;}
 [MaxLength(600)] public string SourceKey {get;set;}="";
 public string Json {get;set;}="{}";
}
public class OfficeCatalog
{
 [Key] public int Id {get;set;}=1;
 public string Json {get;set;}="{}";
 public int Version {get;set;}
}
