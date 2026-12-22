using System.Collections.ObjectModel;
using System.Globalization;
using System.Management.Automation;
using System.Management.Automation.Host;
using System.Security;
using System.Text;

namespace ArkanoBot.Services;

/// <summary>
/// Host de PowerShell propio de la GUI. Write-Host y Write-Progress del bot llegan aquí en todas las
/// versiones de Windows PowerShell: en la 3.0 y la 4.0 (Windows 7 y 8.1) no existe el flujo de
/// información (llegó en la 5.0), así que escucharlo, como hace la versión WinUI, no serviría.
/// </summary>
internal sealed class ArkanoHost(Action<string> onMessage, Action<string> onProgress) : PSHost
{
    private readonly ArkanoHostUI _ui = new(onMessage, onProgress);

    public override CultureInfo CurrentCulture { get; } = CultureInfo.CurrentCulture;
    public override CultureInfo CurrentUICulture { get; } = CultureInfo.CurrentUICulture;
    public override Guid InstanceId { get; } = Guid.NewGuid();
    public override string Name => "ARKANO GUI";
    public override Version Version { get; } = new(1, 0);
    public override PSHostUserInterface UI => _ui;

    /// <summary>Envía el texto que quedó a medias (Write-Host -NoNewline sin fin de línea).</summary>
    public void Flush() => _ui.Flush();

    public override void EnterNestedPrompt() => throw new NotSupportedException();
    public override void ExitNestedPrompt() => throw new NotSupportedException();
    public override void NotifyBeginApplication() { }
    public override void NotifyEndApplication() { }
    public override void SetShouldExit(int exitCode) { }
}

internal sealed class ArkanoHostUI(Action<string> onMessage, Action<string> onProgress) : PSHostUserInterface
{
    private readonly StringBuilder _pending = new();
    private readonly object _gate = new();

    public override PSHostRawUserInterface RawUI { get; } = new ArkanoRawUI();

    public override void Write(string value) => Append(value);
    public override void Write(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string value) => Append(value);
    public override void WriteLine(string value) => Append(value + "\n");
    public override void WriteLine() => Append("\n");
    public override void WriteErrorLine(string value) => Emit("[X] " + value);
    public override void WriteWarningLine(string value) => Emit("[!] " + value);
    public override void WriteVerboseLine(string message) { }
    public override void WriteDebugLine(string message) { }

    public override void WriteProgress(long sourceId, ProgressRecord record)
    {
        if (record.RecordType != ProgressRecordType.Completed && !string.IsNullOrWhiteSpace(record.StatusDescription))
        {
            onProgress(record.StatusDescription);
        }
    }

    public void Flush()
    {
        string? rest = null;
        lock (_gate)
        {
            if (_pending.Length > 0)
            {
                rest = _pending.ToString();
                _pending.Clear();
            }
        }
        if (rest is not null)
        {
            Emit(rest);
        }
    }

    // Write-Host -NoNewline llega en varios trozos: se juntan hasta el fin de línea.
    private void Append(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }
        var lines = new List<string>();
        lock (_gate)
        {
            foreach (var ch in value!)
            {
                if (ch == '\n')
                {
                    lines.Add(_pending.ToString().TrimEnd('\r'));
                    _pending.Clear();
                }
                else
                {
                    _pending.Append(ch);
                }
            }
        }
        foreach (var line in lines)
        {
            Emit(line);
        }
    }

    private void Emit(string text) => onMessage(text);

    // En la GUI el bot nunca pregunta por consola (modo -Gui); si algo lo intenta, se informa del error.
    public override string ReadLine() => throw new NotSupportedException(L.T("La GUI no admite entrada por consola."));
    public override SecureString ReadLineAsSecureString() => throw new NotSupportedException(L.T("La GUI no admite entrada por consola."));

    public override Dictionary<string, PSObject> Prompt(string caption, string message, Collection<FieldDescription> descriptions) =>
        throw new NotSupportedException(L.T("La GUI no admite entrada por consola."));

    public override int PromptForChoice(string caption, string message, Collection<ChoiceDescription> choices, int defaultChoice) =>
        defaultChoice;   // p. ej. confirmaciones de cmdlets: se toma la opción predeterminada

    public override PSCredential PromptForCredential(string caption, string message, string userName, string targetName) =>
        throw new NotSupportedException(L.T("La GUI no admite pedir credenciales por consola."));

    public override PSCredential PromptForCredential(string caption, string message, string userName, string targetName,
        PSCredentialTypes allowedCredentialTypes, PSCredentialUIOptions options) =>
        throw new NotSupportedException(L.T("La GUI no admite pedir credenciales por consola."));
}

/// <summary>Consola ficticia: el bot sólo consulta su ancho para dar formato a los marcos de texto.</summary>
internal sealed class ArkanoRawUI : PSHostRawUserInterface
{
    public override ConsoleColor BackgroundColor { get; set; } = ConsoleColor.Black;
    public override ConsoleColor ForegroundColor { get; set; } = ConsoleColor.Gray;
    public override Size BufferSize { get; set; } = new(100, 3000);
    public override Coordinates CursorPosition { get; set; }
    public override int CursorSize { get; set; } = 25;
    public override bool KeyAvailable => false;
    public override Size MaxPhysicalWindowSize => new(100, 50);
    public override Size MaxWindowSize => new(100, 50);
    public override Coordinates WindowPosition { get; set; }
    public override Size WindowSize { get; set; } = new(100, 50);
    public override string WindowTitle { get; set; } = "ARKANO";

    public override void FlushInputBuffer() { }
    public override BufferCell[,] GetBufferContents(Rectangle rectangle) => new BufferCell[0, 0];
    public override KeyInfo ReadKey(ReadKeyOptions options) => throw new NotSupportedException(L.T("La GUI no admite entrada por consola."));
    public override void ScrollBufferContents(Rectangle source, Coordinates destination, Rectangle clip, BufferCell fill) { }
    public override void SetBufferContents(Coordinates origin, BufferCell[,] contents) { }
    public override void SetBufferContents(Rectangle rectangle, BufferCell fill) { }
}
