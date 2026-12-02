using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;
using OPTIRIUM_FASE2.Services.M3_SmartSvcHost;

namespace OPTIRIUM_FASE2
{
    public partial class App : Application
    {
        private static Mutex _mutex;
        private static bool _isPrimaryInstance;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SW_RESTORE = 9;

        public App()
        {
            DispatcherUnhandledException += (s, e) =>
            {
                TraceLogger.Log("App", "Excepción no controlada en UI", "n/a", false, e.Exception?.ToString() ?? "Desconocido");
                MessageBox.Show("Se produjo un error al iniciar OPTIRIUM:\n\n" + e.Exception?.Message,
                                "OPTIRIUM - Error de Inicio", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                TraceLogger.Log("App", "Excepción no controlada en AppDomain", "n/a", false, ex?.ToString() ?? "Desconocido");
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            // Soporte para reversión silenciosa desde línea de comandos o desinstalador oficial (Inno Setup)
            if (e.Args != null && e.Args.Length > 0)
            {
                foreach (var arg in e.Args)
                {
                    if (arg.Equals("--revert-silent", StringComparison.OrdinalIgnoreCase) ||
                        arg.Equals("/revert-silent", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                            SettingsStore.Load();
                            var optimizer = new WindowsOptimizerService();
                            // Task.Run: ejecuta fuera del contexto de la UI. Sin esto, GetResult() en el hilo de WPF
                            // bloquea las continuaciones de los 'await' y la reversion (y el desinstalador) se cuelgan.
                            System.Threading.Tasks.Task.Run(() => optimizer.RevertAllAsync(null)).GetAwaiter().GetResult();
                        }
                        catch (Exception ex)
                        {
                            TraceLogger.Log("App", "Error en reversión silenciosa CLI", "n/a", false, ex.Message);
                        }
                        finally
                        {
                            Shutdown(0);
                        }
                        return;
                    }
                }
            }

            // Verificación y elevación obligatoria a Administrador (UAC) para garantizar inicio sin errores de permisos
            var safeGuard = new SafeGuardService();
            if (!safeGuard.IsAdministrator())
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        UseShellExecute = true,
                        WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                        FileName = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName,
                        Verb = "runas"
                    };
                    if (e.Args != null && e.Args.Length > 0)
                    {
                        psi.Arguments = string.Join(" ", e.Args);
                    }
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("App", "Elevación UAC cancelada o denegada en OnStartup", "n/a", false, ex.Message);
                    MessageBox.Show(
                        "OPTIRIUM requiere privilegios de Administrador para modificar directivas del sistema, servicios y crear puntos de restauración.\n\nPor favor, acepta la solicitud de elevación de Windows o ejecuta la aplicación como Administrador.",
                        "OPTIRIUM - Permisos de Administrador Requeridos", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                Shutdown();
                return;
            }

            const string mutexName = "OPTIRIUM_SingleInstance_Mutex_Session";
            _mutex = new Mutex(true, mutexName, out bool isNewInstance);
            _isPrimaryInstance = isNewInstance;

            if (!isNewInstance)
            {
                BringExistingInstanceToForeground();
                Shutdown();
                return;
            }

            // Verificación de compatibilidad con Windows 11 (Build >= 22000 / 25H2 / 26H2)
            int build = 0;
            try
            {
                using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        var bStr = k.GetValue("CurrentBuild")?.ToString();
                        int.TryParse(bStr, out build);
                    }
                }
            }
            catch { }

            if (build > 0 && build < 22000)
            {
                var askCompat = MessageBox.Show(
                    "ADVERTENCIA DE COMPATIBILIDAD DE SISTEMA:\n\n" +
                    string.Format("Se ha detectado una versión de Windows (Compilación {0}) anterior a Windows 11 (Build 22000+).\n\n", build) +
                    "OPTIRIUM está diseñado específicamente para Windows 11 (25H2 / 26H2).\n" +
                    "Varias directivas de Inteligencia Artificial (Copilot, Recall, Click to Do) y optimizaciones de barra de tareas y menús contextuales están concebidas exclusivamente para Windows 11.\n\n" +
                    "¿Deseas continuar bajo tu propia responsabilidad?",
                    "OPTIRIUM - Verificación de Sistema Operativo", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (askCompat != MessageBoxResult.Yes)
                {
                    Shutdown();
                    return;
                }
            }

            try
            {
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
                SettingsStore.Load();
                ThemeManager.ApplyFromSettings();
                ThemeManager.StartWatchingSystem();
                AppSession.Instance.StartMonitoring();
                // Captura de línea base en tarea en segundo plano para no congelar el arranque de la interfaz
                System.Threading.Tasks.Task.Run(() => SmartSvcHostService.EnsureOriginalBaselineRecorded());
            }
            catch (Exception ex)
            {
                TraceLogger.Log("App", "Error durante inicialización OnStartup", "n/a", false, ex.Message);
            }

            base.OnStartup(e);
        }

        private static void BringExistingInstanceToForeground()
        {
            try
            {
                var current = Process.GetCurrentProcess();
                var instances = Process.GetProcessesByName(current.ProcessName);
                foreach (var proc in instances)
                {
                    if (proc.Id != current.Id && proc.MainWindowHandle != IntPtr.Zero)
                    {
                        ShowWindow(proc.MainWindowHandle, SW_RESTORE);
                        SetForegroundWindow(proc.MainWindowHandle);
                        return;
                    }
                }
            }
            catch { }

            MessageBox.Show("OPTIRIUM ya se encuentra en ejecución en segundo plano.", "OPTIRIUM", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                // Solo la instancia principal guarda ajustes y libera el mutex.
                // Una segunda instancia nunca cargo SettingsStore: guardar aqui pisaria la linea base de rollback.
                if (_isPrimaryInstance)
                {
                    SettingsStore.Save();
                    _mutex?.ReleaseMutex();
                }
                _mutex?.Dispose();
            }
            catch { }

            base.OnExit(e);
        }
    }
}
