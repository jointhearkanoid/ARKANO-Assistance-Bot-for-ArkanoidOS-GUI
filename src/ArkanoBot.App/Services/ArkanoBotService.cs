using System.Collections;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using ArkanoBot.Models;

namespace ArkanoBot.Services;

/// <summary>
/// Puente entre la GUI y el motor del bot de consola.
/// Aloja un motor de PowerShell 7 dentro de la app (Microsoft.PowerShell.SDK), carga los módulos
/// Arkano.*.psm1 que viajan en la carpeta Bot\ y ejecuta sus funciones de acción, que ya devuelven
/// objetos { Success, Message, RebootRequired, Data } pensados para esta GUI.
/// </summary>
public sealed class ArkanoBotService
{
    private static readonly Lazy<ArkanoBotService> LazyInstance = new(() => new ArkanoBotService());
    public static ArkanoBotService Instance => LazyInstance.Value;

    private static readonly string[] Modules =
    [
        "Arkano.Core", "Arkano.Registry", "Arkano.Software", "Arkano.Optimization",
        "Arkano.Personalization", "Arkano.Toolbox", "Arkano.SystemProtection",
    ];

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _initLock = new();
    private Task? _initTask;
    private Runspace? _runspace;

    private ArkanoBotService() { }

    /// <summary>Mensajes que el bot escribe mientras trabaja (Write-Host / Write-Arkano).</summary>
    public event EventHandler<string>? MessageReceived;

    /// <summary>Progreso de las herramientas del sistema (porcentajes de sfc, dism, chkdsk...).</summary>
    public event EventHandler<string>? ProgressReceived;

    public bool IsReady => _initTask is { IsCompletedSuccessfully: true };

    /// <summary>Prepara el motor (una sola vez). Se puede llamar varias veces sin problema.</summary>
    public Task InitializeAsync()
    {
        lock (_initLock)
        {
            if (_initTask is null || _initTask.IsFaulted)
            {
                _initTask = Task.Run(InitializeCore);
            }
            return _initTask;
        }
    }

    private void InitializeCore()
    {
        var botRoot = AppInfo.BotFolder;
        if (!File.Exists(Path.Combine(botRoot, "ARKANO.ps1")))
        {
            throw new ArkanoBotException(L.F("No se encontró el motor del bot en '{0}'. Reinstala ARKANO.", botRoot));
        }

        // Los módulos del sistema (Defender, Appx, ...) viven en la ruta de Windows PowerShell.
        var systemModules = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\Modules");
        var modulePath = Environment.GetEnvironmentVariable("PSModulePath") ?? string.Empty;
        if (!modulePath.Contains(systemModules, StringComparison.OrdinalIgnoreCase))
        {
            Environment.SetEnvironmentVariable("PSModulePath", string.IsNullOrEmpty(modulePath) ? systemModules : $"{modulePath};{systemModules}");
        }

        // Páginas de códigos OEM (850, 437...) para leer la salida de las herramientas de Windows.
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        var iss = InitialSessionState.CreateDefault2();
        iss.ExecutionPolicy = Microsoft.PowerShell.ExecutionPolicy.Bypass;
        iss.ThreadOptions = PSThreadOptions.ReuseThread;
        _runspace = RunspaceFactory.CreateRunspace(iss);
        _runspace.Open();

        var script = """
            param($Root, [string[]]$Modules)
            $ErrorActionPreference = 'Stop'
            Get-ChildItem -LiteralPath $Root -Recurse -File | Unblock-File -ErrorAction SilentlyContinue
            foreach ($m in $Modules) {
                Import-Module (Join-Path $Root "src\modules\$m.psm1") -Force -Global -DisableNameChecking
            }
            Initialize-Arkano -Root $Root -Gui
            """;
        using var ps = PowerShell.Create();
        ps.Runspace = _runspace;
        ps.AddScript(script).AddArgument(botRoot).AddArgument(Modules);
        ps.Invoke();
        ThrowIfErrors(ps, L.T("No se pudo iniciar el motor del bot"));
        AppLog.Info("Motor del bot iniciado.");
    }

    /// <summary>Ejecuta una función del bot y devuelve los objetos que produce.</summary>
    public Task<IReadOnlyList<PSObject>> InvokeAsync(string command, IDictionary? parameters = null, CancellationToken cancellationToken = default) =>
        InvokeCoreAsync(command, ps =>
        {
            ps.AddCommand(command);
            if (parameters is not null)
            {
                ps.AddParameters(parameters);
            }
        }, cancellationToken);

    /// <summary>
    /// Ejecuta un script de PowerShell en el motor del bot (para consultas de datos). Los valores se
    /// pasan como parámetros (bloque param() del script), nunca concatenados en el texto del script.
    /// </summary>
    public Task<IReadOnlyList<PSObject>> InvokeScriptAsync(string script, IDictionary? parameters = null, CancellationToken cancellationToken = default) =>
        InvokeCoreAsync("script", ps =>
        {
            ps.AddScript(script, useLocalScope: true);
            if (parameters is not null)
            {
                ps.AddParameters(parameters);
            }
        }, cancellationToken);

    private async Task<IReadOnlyList<PSObject>> InvokeCoreAsync(string name, Action<PowerShell> build, CancellationToken cancellationToken)
    {
        await InitializeAsync().ConfigureAwait(false);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                using var ps = PowerShell.Create();
                ps.Runspace = _runspace;
                build(ps);

                // Write-Host -NoNewline llega en varios registros: se juntan hasta el fin de línea.
                var pending = new System.Text.StringBuilder();
                ps.Streams.Information.DataAdded += (s, e) =>
                {
                    var record = ((PSDataCollection<InformationRecord>)s!)[e.Index];
                    if (record.MessageData is HostInformationMessage { NoNewLine: true } partial)
                    {
                        pending.Append(partial.Message);
                        return;
                    }
                    var text = pending.Append(record.MessageData?.ToString() ?? string.Empty).ToString();
                    pending.Clear();
                    MessageReceived?.Invoke(this, L.Bot(text));
                };
                ps.Streams.Progress.DataAdded += (s, e) =>
                {
                    var record = ((PSDataCollection<ProgressRecord>)s!)[e.Index];
                    if (record.RecordType != ProgressRecordType.Completed && !string.IsNullOrWhiteSpace(record.StatusDescription))
                    {
                        ProgressReceived?.Invoke(this, L.Bot(record.StatusDescription));
                    }
                };
                using var registration = cancellationToken.Register(() => ps.BeginStop(null, null));
                var output = ps.Invoke();
                if (pending.Length > 0)
                {
                    MessageReceived?.Invoke(this, L.Bot(pending.ToString()));
                }
                if (output.Count == 0)
                {
                    ThrowIfErrors(ps, L.F("Error al ejecutar {0}", name));
                }
                return (IReadOnlyList<PSObject>)output.Where(o => o is not null).ToList();
            }, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Ejecuta una función de acción del bot y la convierte en <see cref="BotResult"/>.</summary>
    public async Task<BotResult> InvokeActionAsync(string command, IDictionary? parameters = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var output = await InvokeAsync(command, parameters, cancellationToken).ConfigureAwait(false);
            var last = output.LastOrDefault(o => o?.Properties["Success"] is not null);
            return last is null
                ? BotResult.Fail(L.F("{0} no devolvió ningún resultado.", command))
                : BotResult.FromPSObject(last);
        }
        catch (Exception ex)
        {
            AppLog.Error($"Fallo en {command}", ex);
            return BotResult.Fail(L.Bot(ex.Message));
        }
    }

    private static void ThrowIfErrors(PowerShell ps, string context)
    {
        if (!ps.HadErrors || ps.Streams.Error.Count == 0)
        {
            return;
        }
        var detail = string.Join(Environment.NewLine, ps.Streams.Error.Select(e => e.ToString()));
        AppLog.Error($"{context}: {detail}");
        throw new ArkanoBotException($"{context}: {detail}");
    }
}

public sealed class ArkanoBotException(string message) : Exception(message);
