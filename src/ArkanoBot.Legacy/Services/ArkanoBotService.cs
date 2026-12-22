using System.Collections;
using System.Collections.ObjectModel;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using ArkanoBot.Models;

namespace ArkanoBot.Services;

/// <summary>
/// Puente entre la GUI y el motor del bot de consola, como en la versión WinUI, pero sobre el Windows
/// PowerShell del sistema (3.0, 4.0 o 5.1) en lugar de PowerShell 7: .NET Framework 4.8 no puede alojar
/// PowerShell 7. Carga los módulos Arkano.*.psm1 de la carpeta Bot\ y ejecuta sus funciones de acción.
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

    // Se guardan como object: si el equipo no tiene PowerShell 3.0 o posterior, System.Management.Automation
    // no se puede cargar, y así la clase sigue siendo utilizable para informar del problema.
    private object? _runspace;
    private object? _host;

    private ArkanoBotService() { }

    /// <summary>Mensajes que el bot escribe mientras trabaja (Write-Host / Write-Arkano).</summary>
    public event EventHandler<string>? MessageReceived;

    /// <summary>Progreso de las herramientas del sistema (porcentajes de sfc, dism, chkdsk...).</summary>
    public event EventHandler<string>? ProgressReceived;

    public bool IsReady => _initTask is { Status: TaskStatus.RanToCompletion };

    /// <summary>Versión de PowerShell que usa el motor, p. ej. "5.1.19041.1" (vacía hasta que arranca).</summary>
    public string EngineVersion { get; private set; } = string.Empty;

    /// <summary>Prepara el motor (una sola vez). Se puede llamar varias veces sin problema.</summary>
    public Task InitializeAsync()
    {
        lock (_initLock)
        {
            if (_initTask is null || _initTask.IsFaulted)
            {
                _initTask = Task.Run(InitializeGuarded);
            }
            return _initTask;
        }
    }

    private void InitializeGuarded()
    {
        if (!PowerShellRuntime.IsSupportedInstalled)
        {
            throw new ArkanoBotException(PowerShellRuntime.MissingMessage);
        }
        try
        {
            InitializeCore();
        }
        catch (FileNotFoundException ex) when (ex.FileName?.StartsWith("System.Management.Automation", StringComparison.OrdinalIgnoreCase) == true)
        {
            AppLog.Error("No se pudo cargar System.Management.Automation", ex);
            throw new ArkanoBotException(PowerShellRuntime.MissingMessage);
        }
    }

    private void InitializeCore()
    {
        var botRoot = AppInfo.BotFolder;
        if (!File.Exists(Path.Combine(botRoot, "ARKANO.ps1")))
        {
            throw new ArkanoBotException(L.F("No se encontró el motor del bot en '{0}'. Reinstala ARKANO.", botRoot));
        }

        // Igual que "Set-ExecutionPolicy -Scope Process Bypass": afecta sólo a este proceso. Se hace con la
        // variable de entorno porque InitialSessionState.ExecutionPolicy no existe en PowerShell 3.0 y 4.0.
        Environment.SetEnvironmentVariable("PSExecutionPolicyPreference", "Bypass");

        var host = new ArkanoHost(
            text => MessageReceived?.Invoke(this, L.Bot(text)),
            text => ProgressReceived?.Invoke(this, L.Bot(text)));
        var runspace = RunspaceFactory.CreateRunspace(host, InitialSessionState.CreateDefault());
        // STA y un solo hilo: el bot usa objetos COM (accesos directos, Shell.Application...).
        runspace.ApartmentState = ApartmentState.STA;
        runspace.ThreadOptions = PSThreadOptions.ReuseThread;
        runspace.Open();
        _runspace = runspace;
        _host = host;

        const string script = """
            param($Root, [string[]]$Modules)
            $ErrorActionPreference = 'Stop'
            # Unblock-File existe desde PowerShell 3.0.
            Get-ChildItem -LiteralPath $Root -Recurse -File | Unblock-File -ErrorAction SilentlyContinue
            foreach ($m in $Modules) {
                Import-Module (Join-Path $Root "src\modules\$m.psm1") -Force -Global -DisableNameChecking
            }
            Initialize-Arkano -Root $Root -Gui
            $PSVersionTable.PSVersion.ToString()
            """;
        using var ps = PowerShell.Create();
        ps.Runspace = runspace;
        ps.AddScript(script).AddArgument(botRoot).AddArgument(Modules);
        var output = ps.Invoke();
        host.Flush();
        ThrowIfErrors(ps, L.T("No se pudo iniciar el motor del bot"));
        EngineVersion = output.LastOrDefault()?.ToString() ?? string.Empty;
        AppLog.Info($"Motor del bot iniciado (Windows PowerShell {EngineVersion}).");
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
                ps.Runspace = (Runspace)_runspace!;
                build(ps);
                using var registration = cancellationToken.Register(() => ps.BeginStop(null, null));
                Collection<PSObject> output;
                try
                {
                    output = ps.Invoke();
                }
                finally
                {
                    ((ArkanoHost)_host!).Flush();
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
