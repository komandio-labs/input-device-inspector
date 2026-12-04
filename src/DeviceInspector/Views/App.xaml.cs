using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Kontrol.DeviceInspector;

public partial class App : Application
{
    private const string MutexName = "Local\\Kontrol.DeviceInspector.SingleInstance";
    private const string PipeName = "KontrolDeviceInspectorSingleInstancePipe";

    private Mutex? _instanceMutex;
    private bool _ownsMutex;
    private CancellationTokenSource? _pipeCancellation;
    private Task? _pipeListener;

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr windowHandle);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr windowHandle, int command);

    protected override void OnStartup(StartupEventArgs e)
    {
        string? migrationWarning = ApplicationDataPaths.MigrateLegacyData();
        ApplicationLog.Info("app.start", $"version={typeof(App).Assembly.GetName().Version?.ToString(3) ?? "unknown"}; runtime={RuntimeInformation.FrameworkDescription}; os={RuntimeInformation.OSDescription}");
        if (migrationWarning is not null) ApplicationLog.Warning("app-data.migration-incomplete", migrationWarning);
        DispatcherUnhandledException += (_, args) => ApplicationLog.Error("app.dispatcher-unhandled", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ApplicationLog.Error("app.domain-unhandled", args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString() ?? "Unknown unhandled exception"));
        TaskScheduler.UnobservedTaskException += (_, args) => ApplicationLog.Error("app.unobserved-task", args.Exception);
        try
        {
            _instanceMutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
            _ownsMutex = createdNew;
            if (!createdNew)
            {
                try { _ownsMutex = _instanceMutex.WaitOne(0); }
                catch (AbandonedMutexException) { _ownsMutex = true; }
            }
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("app.single-instance-init-failed", ex);
            AppDialog.Show(null, $"Input Device Inspector could not enforce single-instance behavior.\n\n{ex.Message}",
                "Startup failed", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        if (!_ownsMutex)
        {
            ApplicationLog.Info("app.instance-forwarded");
            ForwardActivationToExistingInstance();
            _instanceMutex?.Dispose();
            _instanceMutex = null;
            Shutdown(0);
            return;
        }

        _pipeCancellation = new CancellationTokenSource();
        _pipeListener = ListenForActivationAsync(_pipeCancellation.Token);
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _pipeCancellation?.Cancel();
        _pipeCancellation?.Dispose();
        _pipeCancellation = null;
        if (_ownsMutex && _instanceMutex is not null)
        {
            try { _instanceMutex.ReleaseMutex(); } catch { }
            _ownsMutex = false;
        }
        _instanceMutex?.Dispose();
        _instanceMutex = null;
        ApplicationLog.Info("app.exit", $"exitCode={e.ApplicationExitCode}");
        base.OnExit(e);
    }

    private static void ForwardActivationToExistingInstance()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.Asynchronous);
            pipe.ConnectAsync(timeout.Token).GetAwaiter().GetResult();
            using var writer = new StreamWriter(pipe) { AutoFlush = true };
            writer.WriteLine("activate");
        }
        catch
        {
            // The first process may still be creating its pipe listener; it remains the sole instance.
        }
    }

    private async Task ListenForActivationAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.In,
                    maxNumberOfServerInstances: 1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                using var reader = new StreamReader(pipe);
                string? message = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (string.Equals(message, "activate", StringComparison.Ordinal))
                    await Dispatcher.InvokeAsync(ActivateMainWindow);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                if (!cancellationToken.IsCancellationRequested)
                    await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private void ActivateMainWindow()
    {
        if (MainWindow is not Window window) return;
        if (!window.IsVisible) window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
        var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero)
        {
            ShowWindow(handle, 9);
            SetForegroundWindow(handle);
        }
    }
}
