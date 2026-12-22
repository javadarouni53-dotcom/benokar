namespace DaftarMan.Services;
public record AppStorage(string Root)
{
    public string Folder(string name) => Path.Combine(Root, name);
}
