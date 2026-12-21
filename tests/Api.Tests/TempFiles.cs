namespace Api.Tests;

// Helpers IO pour les fichiers/dossiers temporaires des tests (best-effort : un temp figé ne doit pas faire échouer un test).
public static class TempFiles
{
    // Retourne un chemin temp unique (le fichier lui-même n'est pas créé — ex. SQLite le crée à la connexion).
    public static string NewFilePath(string prefix, string extension) =>
        Path.Combine(Path.GetTempPath(), $"{prefix}-{Guid.NewGuid():N}{extension}");

    public static string NewDirectoryPath(string prefix)
    {
        string path = Path.Combine(Path.GetTempPath(), $"{prefix}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    public static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { }
    }

    public static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); } catch (IOException) { }
    }
}
