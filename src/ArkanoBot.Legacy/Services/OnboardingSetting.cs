namespace ArkanoBot.Services;

/// <summary>
/// Si ya se completó el asistente de bienvenida del primer inicio. Se guarda como un archivo vacío en
/// %LocalAppData%\ARKANO\GUI\onboarding.done (settings.json es de la versión WinUI y no se toca).
/// </summary>
public static class OnboardingSetting
{
    private static readonly string FilePath = Path.Combine(AppInfo.DataFolder, "onboarding.done");

    public static bool IsCompleted => File.Exists(FilePath);

    /// <summary>Devuelve false si no se pudo guardar (el motivo queda en el registro).</summary>
    public static bool Save(bool completed)
    {
        try
        {
            if (completed)
            {
                File.WriteAllText(FilePath, string.Empty);
            }
            else
            {
                File.Delete(FilePath);
            }
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error("No se pudo guardar el estado del asistente de bienvenida", ex);
            return false;
        }
    }
}
