using System.Globalization;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace ArkanoBot.Localization;

/// <summary>
/// Idiomas de ARKANO (compartido por la app WinUI y la WPF). El texto de origen es el español que está en el
/// código, y sirve de clave en el catálogo inglés (en.json). Si falta una traducción se muestra el español.
/// </summary>
public static class L
{
    public const string Auto = "System";
    public const string Spanish = "es";
    public const string English = "en";

    private static readonly CultureInfo WindowsCulture = CultureInfo.CurrentCulture;
    private static readonly CultureInfo WindowsUICulture = CultureInfo.CurrentUICulture;
    private static readonly Dictionary<string, string> Catalog = LoadCatalog();
    private static readonly Lazy<Translator> ToEnglish = new(() => new Translator(Catalog));
    private static readonly Lazy<Translator> ToSpanish = new(() =>
    {
        var reverse = new Dictionary<string, string>();
        foreach (var pair in Catalog)
        {
            if (!reverse.ContainsKey(pair.Value))
            {
                reverse.Add(pair.Value, pair.Key);
            }
        }
        return new Translator(reverse);
    });

    public static bool IsEnglish { get; private set; }

    /// <summary>Etiqueta BCP-47 del idioma en uso.</summary>
    public static string Tag => IsEnglish ? "en-US" : "es-ES";

    /// <summary>Aplica el idioma: "System" (el de Windows: español, o inglés si es cualquier otro), "es" o "en".</summary>
    public static void Apply(string? setting)
    {
        IsEnglish = setting switch
        {
            Spanish => false,
            English => true,
            _ => WindowsUICulture.TwoLetterISOLanguageName != Spanish,
        };
        // Fechas y números: se respeta el formato regional de Windows si ya está en el idioma elegido.
        var culture = WindowsCulture.TwoLetterISOLanguageName == (IsEnglish ? English : Spanish)
            ? WindowsCulture
            : CultureInfo.GetCultureInfo(Tag);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
    }

    /// <summary>Traduce un texto fijo de la interfaz.</summary>
    public static string T(string spanish) =>
        IsEnglish && Catalog.TryGetValue(spanish, out var english) ? english : spanish;

    /// <summary>Traduce una plantilla con {0}, {1}... y la completa.</summary>
    public static string F(string spanish, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, T(spanish), args);

    /// <summary>
    /// Traduce un texto ya formado que viene del motor del bot (mensajes, catálogos de programas y ajustes):
    /// busca el texto exacto o la plantilla que encaja. El motor siempre escribe en español.
    /// </summary>
    public static string Bot(string? text) =>
        string.IsNullOrEmpty(text) ? string.Empty : IsEnglish ? ToEnglish.Value.Translate(text!) : text!;

    /// <summary>Texto de origen (español) de uno ya traducido, para guardarlo sin depender del idioma.</summary>
    public static string Source(string text) => IsEnglish ? ToSpanish.Value.Translate(text) : text;

    private static Dictionary<string, string> LoadCatalog()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ArkanoBot.Localization.en.json")!;
        var serializer = new DataContractJsonSerializer(typeof(Dictionary<string, string>),
            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
        return (Dictionary<string, string>)serializer.ReadObject(stream)!;
    }

    private sealed class Translator
    {
        private const int MinLiteralLetters = 5;
        private const int MaxDepth = 4;
        private static readonly Regex Placeholder = new(@"\{(\d+)(?::[^}]*)?\}");
        // Marcas que Write-Arkano pone delante de sus mensajes.
        private static readonly Regex Prefix = new(@"^\s*(?:ARKANO > |\[OK\] |\[!\] |\[X\] |>> )?");

        private readonly Dictionary<string, string> _exact;
        private readonly List<(string Anchor, Regex Pattern, string Output, int Weight)> _templates = new();

        public Translator(Dictionary<string, string> map)
        {
            _exact = map;
            foreach (var pair in map)
            {
                if (!Placeholder.IsMatch(pair.Key))
                {
                    continue;
                }
                var pattern = new StringBuilder("^");
                var anchor = string.Empty;
                var weight = 0;
                var last = 0;
                void AddLiteral(string literal)
                {
                    pattern.Append(Regex.Escape(literal));
                    weight += literal.Count(char.IsLetter);
                    if (literal.Length > anchor.Length)
                    {
                        anchor = literal;
                    }
                }
                foreach (Match match in Placeholder.Matches(pair.Key))
                {
                    AddLiteral(pair.Key.Substring(last, match.Index - last));
                    pattern.Append("(?<p").Append(match.Groups[1].Value).Append(">.*?)");
                    last = match.Index + match.Length;
                }
                AddLiteral(pair.Key.Substring(last));
                if (weight >= MinLiteralLetters)
                {
                    _templates.Add((anchor, new Regex(pattern.Append('$').ToString(), RegexOptions.Singleline), pair.Value, weight));
                }
            }
            // Primero las plantillas más concretas.
            _templates.Sort((a, b) => b.Weight.CompareTo(a.Weight));
        }

        public string Translate(string text) => Translate(text, 0);

        private string Translate(string text, int depth)
        {
            if (_exact.TryGetValue(text, out var exact))
            {
                return exact;
            }
            var prefix = Prefix.Match(text).Value;
            var body = text.Substring(prefix.Length);
            var trimmed = body.TrimEnd();
            if (trimmed.Length == 0)
            {
                return text;
            }
            var tail = body.Substring(trimmed.Length);
            if (_exact.TryGetValue(trimmed, out exact))
            {
                return prefix + exact + tail;
            }
            if (depth >= MaxDepth)
            {
                return text;
            }
            foreach (var (anchor, pattern, output, _) in _templates)
            {
                if (trimmed.IndexOf(anchor, StringComparison.Ordinal) < 0)
                {
                    continue;
                }
                var match = pattern.Match(trimmed);
                if (match.Success)
                {
                    return prefix + Placeholder.Replace(output,
                        m => Translate(match.Groups["p" + m.Groups[1].Value].Value, depth + 1)) + tail;
                }
            }
            return text;
        }
    }
}
