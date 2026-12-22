using System.Collections;
using System.Text;
using ArkanoBot.Models;
using ArkanoBot.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace ArkanoBot.Controls;

/// <summary>
/// Ejecuta acciones del bot y muestra su progreso y su resultado. Cada página de sección tiene uno.
/// </summary>
public sealed partial class OperationPanel : UserControl
{
    private const int MaxLines = 2000;

    private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();
    private readonly List<string> _lines = [];
    private bool _flushQueued;

    public OperationPanel()
    {
        InitializeComponent();
    }

    /// <summary>Sección a la que llevan las herramientas que se registran en "Usado recientemente".</summary>
    public string RecentTag { get; set; } = string.Empty;

    /// <summary>Comandos del bot que se registran en "Usado recientemente": nombre visible e icono.</summary>
    public IReadOnlyDictionary<string, (string Label, string Glyph)>? RecentCommands { get; set; }

    /// <summary>Indica si hay una acción en curso.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Se produce al empezar y al terminar una acción (para desactivar los botones de la página).</summary>
    public event EventHandler? BusyChanged;

    /// <summary>Ejecuta una función de acción del bot mostrando el progreso.</summary>
    /// <param name="showOutput">Abre la salida en vivo (útil para sfc, dism, chkdsk, ping...).</param>
    /// <param name="recent">Nombre corto de la herramienta para "Usado recientemente" (requiere <see cref="RecentTag"/>).</param>
    public async Task<BotResult> RunAsync(string title, string command, IDictionary? parameters = null, bool showOutput = false,
        string? recent = null, string recentGlyph = "\uE90F")
    {
        Begin(title, showOutput);
        try
        {
            var result = await ArkanoBotService.Instance.InvokeActionAsync(command, parameters);
            ShowResult(result);
            if (recent is null && RecentCommands?.TryGetValue(command, out var known) == true)
            {
                (recent, recentGlyph) = known;
            }
            if (recent is not null && RecentTag.Length > 0)
            {
                RecentService.Add(recent, recentGlyph, RecentTag);
            }
            return result;
        }
        finally
        {
            End();
        }
    }

    /// <summary>Ejecuta cualquier tarea asíncrona con el mismo indicador de progreso.</summary>
    public async Task<T> RunAsync<T>(string title, Func<Task<T>> work, bool showOutput = false)
    {
        Begin(title, showOutput);
        try
        {
            return await work();
        }
        finally
        {
            End();
        }
    }

    public void ShowResult(BotResult result, string? title = null)
    {
        var text = result.Message;
        if (result.Success && result.RebootRequired)
        {
            text += L.T(" Algunos cambios se aplicarán por completo después de reiniciar el equipo.");
        }
        Show(result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Error,
             title ?? (result.Success ? L.T("Listo") : L.T("No se pudo completar")), text, result.RebootRequired);
    }

    public void Show(InfoBarSeverity severity, string title, string message, bool offerReboot = false)
    {
        ResultBar.Severity = severity;
        ResultBar.Title = title;
        ResultBar.Message = message;
        RebootButton.Visibility = offerReboot ? Visibility.Visible : Visibility.Collapsed;
        ResultBar.IsOpen = true;
        BringIntoViewSoon();
    }

    public void HideResult() => ResultBar.IsOpen = false;

    // El panel está arriba de la página: si el botón pulsado queda más abajo, se desplaza hasta él.
    private void BringIntoViewSoon() =>
        _dispatcher.TryEnqueue(DispatcherQueuePriority.Low, () => StartBringIntoView(new BringIntoViewOptions { AnimationDesired = true, VerticalAlignmentRatio = 0 }));

    private void Begin(string title, bool showOutput)
    {
        IsBusy = true;
        BusyChanged?.Invoke(this, EventArgs.Empty);
        ResultBar.IsOpen = false;
        ProgressTitle.Text = title;
        ProgressDetail.Text = L.T("Trabajando...");
        ProgressCard.Visibility = Visibility.Visible;
        BringIntoViewSoon();

        lock (_lines)
        {
            _lines.Clear();
        }
        OutputText.Text = string.Empty;
        ShowOutputLink.Visibility = Visibility.Collapsed;
        ShowOutputLink.Content = L.T("Ver la salida de la operación");
        OutputExpander.Visibility = Visibility.Collapsed;
        OutputExpander.IsExpanded = showOutput;
        if (showOutput)
        {
            OutputExpander.Visibility = Visibility.Visible;
        }

        ArkanoBotService.Instance.MessageReceived += OnMessage;
        ArkanoBotService.Instance.ProgressReceived += OnProgress;
    }

    private void End()
    {
        ArkanoBotService.Instance.MessageReceived -= OnMessage;
        ArkanoBotService.Instance.ProgressReceived -= OnProgress;
        ProgressCard.Visibility = Visibility.Collapsed;
        FlushOutput();
        // Al terminar, la salida se oculta; en el resultado queda el enlace "Ver la salida de la operación".
        OutputExpander.Visibility = Visibility.Collapsed;
        ShowOutputLink.Visibility = OutputText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        IsBusy = false;
        BusyChanged?.Invoke(this, EventArgs.Empty);
    }

    // Los mensajes llegan desde el hilo del motor: se agrupan y se pintan en el hilo de la interfaz.
    private void OnMessage(object? sender, string message)
    {
        lock (_lines)
        {
            _lines.Add(message.TrimEnd());
            if (_lines.Count > MaxLines)
            {
                _lines.RemoveRange(0, _lines.Count - MaxLines);
            }
            if (_flushQueued)
            {
                return;
            }
            _flushQueued = true;
        }
        _dispatcher.TryEnqueue(DispatcherQueuePriority.Low, FlushOutput);
    }

    private void OnProgress(object? sender, string status) =>
        _dispatcher.TryEnqueue(() => ProgressDetail.Text = status.Trim());

    private void FlushOutput()
    {
        string text;
        string? last;
        lock (_lines)
        {
            _flushQueued = false;
            text = string.Join(Environment.NewLine, _lines);
            last = _lines.LastOrDefault(l => !string.IsNullOrWhiteSpace(l));
        }
        if (text.Length == 0)
        {
            return;
        }
        OutputText.Text = text;
        if (IsBusy)
        {
            OutputExpander.Visibility = Visibility.Visible;
        }
        if (IsBusy && last is not null)
        {
            ProgressDetail.Text = last.Trim();
        }
        OutputScroll.UpdateLayout();
        OutputScroll.ChangeView(null, OutputScroll.ScrollableHeight, null, true);
    }

    private void ShowOutput_Click(object sender, RoutedEventArgs e)
    {
        var show = OutputExpander.Visibility != Visibility.Visible;
        OutputExpander.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        OutputExpander.IsExpanded = show;
        ShowOutputLink.Content = show ? L.T("Ocultar la salida") : L.T("Ver la salida de la operación");
    }

    private void CopyOutput_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText(OutputText.Text);
        Clipboard.SetContent(package);
    }

    private async void Reboot_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = L.T("¿Reiniciar el equipo ahora?"),
            Content = L.T("Guarda tu trabajo antes de continuar. El equipo se reiniciará en 10 segundos."),
            PrimaryButtonText = L.T("Reiniciar"),
            CloseButtonText = L.T("Más tarde"),
            DefaultButton = ContentDialogButton.Close,
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "shutdown.exe"),
                Arguments = L.T("/r /t 10 /c \"ARKANO: reinicio para terminar de aplicar los cambios.\""),
                CreateNoWindow = true,
                UseShellExecute = false,
            });
        }
    }
}
