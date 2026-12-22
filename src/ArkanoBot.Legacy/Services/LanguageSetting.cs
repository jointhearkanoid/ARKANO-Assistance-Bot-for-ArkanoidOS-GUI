namespace ArkanoBot.Services;

/// <summary>Idioma elegido (System, es o en), guardado en %LocalAppData%\ARKANO\GUI\language.txt.</summary>
public static class LanguageSetting
{
    private static readonly string FilePath = Path.Combine(AppInfo.DataFolder, "language.txt");

    public static string Current { get; private set; } = Load();

    public static void Save(string language)
    {
        Current = language;
        try
        {
            File.WriteAllText(FilePath, language);
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudo guardar el idioma", ex);
        }
    }

    private static string Load()
    {
        try
        {
            return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : L.Auto;
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudo leer el idioma", ex);
            return L.Auto;
        }
    }
}
