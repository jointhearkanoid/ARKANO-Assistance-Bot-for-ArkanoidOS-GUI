namespace ArkanoBot.Services;

/// <summary>Elemento de "Usado recientemente" en el Panel de control.</summary>
public sealed class RecentEntry
{
    public string Title { get; set; } = string.Empty;
    public string Glyph { get; set; } = "\uE81C";
    /// <summary>Sección del menú lateral (Software, Optimization, Toolbox...).</summary>
    public string Tag { get; set; } = string.Empty;
    /// <summary>Subpágina: "tweak:&lt;id&gt;", "category:&lt;id&gt;", "page:&lt;nombre&gt;" o vacío.</summary>
    public string Target { get; set; } = string.Empty;
    public DateTime When { get; set; }
}

/// <summary>Secciones, ajustes y herramientas usados recientemente (se guardan en settings.json).</summary>
public static class RecentService
{
    private const int MaxItems = 8;

    public static event EventHandler? Changed;

    public static IReadOnlyList<RecentEntry> Items => AppSettings.Current.Recent;

    public static void Add(string title, string glyph, string tag, string target = "")
    {
        var list = AppSettings.Current.Recent;
        title = L.Source(title);   // Se guarda en español para poder mostrarlo en cualquier idioma
        list.RemoveAll(r => r.Title == title);
        list.Insert(0, new RecentEntry { Title = title, Glyph = glyph, Tag = tag, Target = target, When = DateTime.Now });
        if (list.Count > MaxItems)
        {
            list.RemoveRange(MaxItems, list.Count - MaxItems);
        }
        AppSettings.Current.Save();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void Clear()
    {
        AppSettings.Current.Recent.Clear();
        AppSettings.Current.Save();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>"Hace 5 min", "Hoy, 14:20", "Ayer"...</summary>
    public static string Describe(DateTime when)
    {
        var span = DateTime.Now - when;
        if (span.TotalMinutes < 1) return L.T("Hace un momento");
        if (span.TotalMinutes < 60) return L.F("Hace {0} min", (int)span.TotalMinutes);
        if (when.Date == DateTime.Today) return L.F("Hoy, {0:HH:mm}", when);
        if (when.Date == DateTime.Today.AddDays(-1)) return L.F("Ayer, {0:HH:mm}", when);
        return when.ToString(L.T("d 'de' MMMM, HH:mm"));
    }
}
