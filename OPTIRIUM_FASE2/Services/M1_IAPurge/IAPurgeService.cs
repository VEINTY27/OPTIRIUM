using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.Services.M1_IAPurge
{
    public class IAStatus
    {
        public bool CopilotDisabled { get; set; }
        public bool RecallDisabled { get; set; }
        public bool TelemetryDisabled { get; set; }
        public bool WidgetsDisabled { get; set; }

        public bool EdgeBackgroundDisabled { get; set; }
        public bool WindowsSuggestionsDisabled { get; set; }
        public bool TypingTelemetryDisabled { get; set; }

        public bool PaintAiDisabled { get; set; }
        public bool OfficeAiDisabled { get; set; }
        public bool ClickToDoDisabled { get; set; }
        public bool ThirdPartyTelemetryDisabled { get; set; }
        public bool BitLockerAutoEncryptionPrevented { get; set; }
        public bool WpbtDisabled { get; set; }
        public bool WiFiSenseDisabled { get; set; }
        public bool AppPermissionsRestricted { get; set; }
        public bool UcpdDisabled { get; set; }
        public bool SecurityUpdatesOnlyEnabled { get; set; }
    }

    /// <summary>
    /// Módulo M1 - AI & Privacy Purge (Purga de IA y Telemetría).
    /// Desactiva de forma atómica y segura los servicios de IA y rastreo de Windows 11
    /// mediante directivas oficiales de registro y control de servicios.
    /// </summary>
    public class IAPurgeService
    {
        private const string CopilotPolicyPath    = @"Software\Policies\Microsoft\Windows\WindowsCopilot";
        private const string AIPolicyPath         = @"Software\Policies\Microsoft\Windows\WindowsAI";
        private const string TelemetryPolicyPath  = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
        private const string DshPolicyPath        = @"SOFTWARE\Policies\Microsoft\Dsh";
        private const string ExplorerAdvancedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        private const string EdgePolicyPath       = @"SOFTWARE\Policies\Microsoft\Edge";
        private const string ContentDeliveryPath  = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        private const string InputPersonalizationPath = @"Software\Microsoft\InputPersonalization";
        private const string WindowsUpdatePolicyPath = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";

        private static readonly string[] TelemetryScheduledTasks =
        {
            @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
            @"\Microsoft\Windows\Application Experience\ProgramDataUpdater",
            @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator"
        };

        /// <summary>
        /// Obtiene el estado actual de los componentes de IA y telemetría consultando el Registro y Servicios.
        /// </summary>
        public async Task<IAStatus> GetCurrentStatusAsync()
        {
            return await Task.Run(() =>
            {
                var status = new IAStatus();

                status.CopilotDisabled =
                    CheckRegistryDword(Registry.CurrentUser,  CopilotPolicyPath, "TurnOffWindowsCopilot", 1) ||
                    CheckRegistryDword(Registry.LocalMachine, CopilotPolicyPath, "TurnOffWindowsCopilot", 1);

                status.RecallDisabled =
                    CheckRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableAIDataAnalysis", 1) ||
                    CheckRegistryDword(Registry.CurrentUser,  AIPolicyPath, "DisableAIDataAnalysis", 1);

                bool telemKey = CheckRegistryDword(Registry.LocalMachine, TelemetryPolicyPath, "AllowTelemetry", 0);
                bool serviceDisabled = IsServiceDisabled("DiagTrack");
                status.TelemetryDisabled = telemKey || serviceDisabled;

                status.WidgetsDisabled =
                    CheckRegistryDword(Registry.LocalMachine, DshPolicyPath, "AllowNewsAndInterests", 0) ||
                    CheckRegistryDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Widgets", "AllowWidgets", 0) ||
                    CheckRegistryDword(Registry.CurrentUser,  @"Software\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0);

                status.EdgeBackgroundDisabled =
                    CheckRegistryDword(Registry.LocalMachine, EdgePolicyPath, "StartupBoostEnabled", 0) &&
                    CheckRegistryDword(Registry.LocalMachine, EdgePolicyPath, "BackgroundModeEnabled", 0);

                status.WindowsSuggestionsDisabled =
                    CheckRegistryDword(Registry.CurrentUser, ContentDeliveryPath, "SubscribedContent-338389Enabled", 0);

                status.TypingTelemetryDisabled =
                    CheckRegistryDword(Registry.CurrentUser, InputPersonalizationPath, "RestrictImplicitInkCollection", 1);

                status.PaintAiDisabled =
                    CheckRegistryDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Paint", "DisableImageCreator", 1) ||
                    CheckRegistryDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Paint", "DisableImageCreator", 1);

                status.OfficeAiDisabled =
                    CheckRegistryDword(Registry.CurrentUser, @"software\policies\microsoft\office\common\clienttelemetry", "DisableTelemetry", 1);

                status.ClickToDoDisabled =
                    CheckRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableClickToDo", 1);

                status.ThirdPartyTelemetryDisabled =
                    !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("POWERSHELL_TELEMETRY_OPTOUT", EnvironmentVariableTarget.Machine)) ||
                    IsServiceDisabled("NvTelemetryContainer");

                status.BitLockerAutoEncryptionPrevented =
                    CheckRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\BitLocker", "PreventDeviceEncryption", 1);

                status.WpbtDisabled =
                    CheckRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager", "DisableEngine", 1);

                status.WiFiSenseDisabled =
                    CheckRegistryDword(Registry.LocalMachine, @"Software\Microsoft\PolicyManager\default\WiFi\AllowWiFiHotSpotReporting", "Value", 0);

                status.AppPermissionsRestricted =
                    CheckRegistryDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsAccessLocation", 2);

                status.UcpdDisabled = IsServiceDisabled("UCPD");

                status.SecurityUpdatesOnlyEnabled =
                    CheckRegistryDword(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdates", 1);

                return status;
            });
        }

        /// <summary>
        /// Activa o desactiva Microsoft Copilot en Windows 11.
        /// </summary>
        public async Task<bool> SetCopilotDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string prev = GetRegistryDwordStr(Registry.CurrentUser, CopilotPolicyPath, "TurnOffWindowsCopilot");
                    bool ok;

                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.CurrentUser,  CopilotPolicyPath, "TurnOffWindowsCopilot", 1);
                        bool b2 = SetRegistryDword(Registry.LocalMachine, CopilotPolicyPath, "TurnOffWindowsCopilot", 1);
                        bool b3 = SetRegistryDword(Registry.CurrentUser,  ExplorerAdvancedPath, "ShowCopilotButton", 0);
                        bool b4 = SetRegistryDword(Registry.CurrentUser,  ExplorerAdvancedPath, "AutoOpenCopilotLargeScreens", 0);
                        bool b5 = SetRegistryDword(Registry.CurrentUser,  ExplorerAdvancedPath, "IsCopilotAvailable", 0);
                        bool b6 = SetRegistryDword(Registry.LocalMachine, CopilotPolicyPath, "AllowCopilotRuntime", 0);
                        ok = b1 || b2 || b3 || b4;

                        // Terminar procesos activos de la app Copilot si existen
                        foreach (var name in new[] { "Copilot", "WindowsCopilot" })
                        {
                            try
                            {
                                foreach (var p in Process.GetProcessesByName(name))
                                {
                                    try { p.Kill(); } catch { }
                                    finally { p.Dispose(); }
                                }
                            }
                            catch { }
                        }
                    }
                    else
                    {
                        // Rollback limpio: borrar las directivas inyectadas para dejar el Registro en estado "No configurado" de fábrica
                        DeleteRegistryValue(Registry.CurrentUser, CopilotPolicyPath, "TurnOffWindowsCopilot");
                        DeleteRegistryValue(Registry.LocalMachine, CopilotPolicyPath, "TurnOffWindowsCopilot");
                        DeleteRegistryValue(Registry.LocalMachine, CopilotPolicyPath, "AllowCopilotRuntime");
                        DeleteRegistryValue(Registry.CurrentUser, ExplorerAdvancedPath, "ShowCopilotButton");
                        DeleteRegistryValue(Registry.CurrentUser, ExplorerAdvancedPath, "AutoOpenCopilotLargeScreens");
                        DeleteRegistryValue(Registry.CurrentUser, ExplorerAdvancedPath, "IsCopilotAvailable");
                        ok = true;
                    }

                    TraceLogger.Log("M1", "Copilot " + (disable ? "inhabilitado (directivas de registro aplicadas)" : "restaurado a fábrica (directivas eliminadas)"), prev, ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetCopilotDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Activa o desactiva Windows Recall y análisis de capturas por IA.
        /// </summary>
        public async Task<bool> SetRecallDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string prev = GetRegistryDwordStr(Registry.LocalMachine, AIPolicyPath, "DisableAIDataAnalysis");
                    bool ok;

                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableAIDataAnalysis", 1);
                        bool b2 = SetRegistryDword(Registry.CurrentUser,  AIPolicyPath, "DisableAIDataAnalysis", 1);
                        bool b3 = SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "AllowSnapshotAnalysis", 0);
                        ok = b1 || b2;
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "DisableAIDataAnalysis");
                        DeleteRegistryValue(Registry.CurrentUser,  AIPolicyPath, "DisableAIDataAnalysis");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "AllowSnapshotAnalysis");
                        ok = true;
                    }

                    TraceLogger.Log("M1", "Recall/IA " + (disable ? "inhabilitado" : "restaurado a fábrica (directivas eliminadas)"), prev, ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetRecallDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura la telemetría: directiva, servicios DiagTrack/dmwappushservice
        /// y tareas programadas de telemetría de Windows.
        /// En Windows Home/Pro, AllowTelemetry=0 se ajusta al mínimo permitido por el SO (1)
        /// y el servicio DiagTrack se detiene completamente junto a las tareas programadas.
        /// </summary>
        public async Task<bool> SetTelemetryDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string prev = GetRegistryDwordStr(Registry.LocalMachine, TelemetryPolicyPath, "AllowTelemetry");

                    // 1. Registro respetando línea base previa
                    bool regOk = false;
                    if (disable)
                    {
                        regOk = SetRegistryDword(Registry.LocalMachine, TelemetryPolicyPath, "AllowTelemetry", 0);
                    }
                    else
                    {
                        if (SettingsStore.OriginalTelemetryPolicy >= 0)
                        {
                            regOk = SetRegistryDword(Registry.LocalMachine, TelemetryPolicyPath, "AllowTelemetry", SettingsStore.OriginalTelemetryPolicy);
                        }
                        else
                        {
                            regOk = DeleteRegistryValue(Registry.LocalMachine, TelemetryPolicyPath, "AllowTelemetry");
                        }
                    }

                    // 2. Servicios
                    var r1 = RunSc(disable ? "config DiagTrack start= disabled" : "config DiagTrack start= auto");
                    RunSc(disable ? "config dmwappushservice start= disabled" : "config dmwappushservice start= demand");
                    if (disable)
                    {
                        RunSc("stop DiagTrack");
                        RunSc("stop dmwappushservice");
                    }
                    else
                    {
                        RunSc("start DiagTrack");
                    }

                    // 3. Tareas programadas de telemetría
                    foreach (var task in TelemetryScheduledTasks)
                    {
                        RunSchTasks(task, disable ? "/Disable" : "/Enable");
                    }

                    bool ok = regOk || r1.Success;
                    TraceLogger.Log("M1", "Telemetría DiagTrack " + (disable ? "detenida y deshabilitada" : "restaurada"), prev, ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetTelemetryDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o activa el feed de noticias y widgets en Windows 11 mediante directivas oficiales Dsh y Windows Widgets.
        /// </summary>
        public async Task<bool> SetWidgetsDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string prev = GetRegistryDwordStr(Registry.CurrentUser, ExplorerAdvancedPath, "TaskbarDa");
                    bool ok;
                    if (disable)
                    {
                        bool bTaskbar = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedPath, "TaskbarDa", 0);
                        bool b1 = SetRegistryDword(Registry.LocalMachine, DshPolicyPath, "AllowNewsAndInterests", 0);
                        bool b2 = SetRegistryDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Widgets", "AllowWidgets", 0);

                        // Terminar procesos activos de widgets si existen en memoria
                        foreach (var name in new[] { "Widgets", "WidgetService" })
                        {
                            try
                            {
                                foreach (var p in Process.GetProcessesByName(name))
                                {
                                    try { p.Kill(); } catch { }
                                    finally { p.Dispose(); }
                                }
                            }
                            catch { }
                        }
                        ok = bTaskbar || b1 || b2;
                    }
                    else
                    {
                        // Rollback limpio a fábrica: reactivar icono y borrar directivas forzadas
                        SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedPath, "TaskbarDa", 1);
                        DeleteRegistryValue(Registry.LocalMachine, DshPolicyPath, "AllowNewsAndInterests");
                        DeleteRegistryValue(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Widgets", "AllowWidgets");
                        ok = true;
                    }
                    TraceLogger.Log("M1", "Widgets MSN/Noticias " + (disable ? "ocultos y deshabilitados" : "activados"), prev, ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetWidgetsDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura procesos en segundo plano de Microsoft Edge (StartupBoost y BackgroundMode).
        /// </summary>
        public async Task<bool> SetEdgeBackgroundModeDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (disable)
                    {
                        SetRegistryDword(Registry.LocalMachine, EdgePolicyPath, "StartupBoostEnabled", 0);
                        SetRegistryDword(Registry.LocalMachine, EdgePolicyPath, "BackgroundModeEnabled", 0);
                        SetRegistryDword(Registry.LocalMachine, EdgePolicyPath, "PersonalizationReportingEnabled", 0);
                        SetRegistryDword(Registry.LocalMachine, EdgePolicyPath, "HubsSidebarEnabled", 0);
                        SetRegistryDword(Registry.LocalMachine, EdgePolicyPath, "CopilotPageAction", 0);

                        // Cerrar procesos de Edge en segundo plano SOLO si no hay ninguna ventana de Edge abierta.
                        // Los procesos hijos (pestañas, GPU, red) no tienen ventana propia: matarlos con Edge abierto cierra pestañas activas.
                        try
                        {
                            var edgeProcs = Process.GetProcessesByName("msedge");
                            bool edgeVisible = false;
                            foreach (var pv in edgeProcs)
                            {
                                try { if (pv.MainWindowHandle != IntPtr.Zero) { edgeVisible = true; break; } } catch { }
                            }
                            foreach (var p in edgeProcs)
                            {
                                try { if (!edgeVisible) p.Kill(); }
                                catch { }
                                finally { p.Dispose(); }
                            }
                        }
                        catch { }

                        // Garantizar que la compresión de memoria (MMAgent) esté activa para evitar saturación de RAM
                        try { PsUtil.RunPs("Enable-MMAgent -mc", 5000); } catch { }

                        TraceLogger.Log("M1", "Edge debloat y optimización en segundo plano: Aplicado (procesos huérfanos purgados)", "n/a", true);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, EdgePolicyPath, "StartupBoostEnabled");
                        DeleteRegistryValue(Registry.LocalMachine, EdgePolicyPath, "BackgroundModeEnabled");
                        DeleteRegistryValue(Registry.LocalMachine, EdgePolicyPath, "PersonalizationReportingEnabled");
                        DeleteRegistryValue(Registry.LocalMachine, EdgePolicyPath, "HubsSidebarEnabled");
                        DeleteRegistryValue(Registry.LocalMachine, EdgePolicyPath, "CopilotPageAction");
                        TraceLogger.Log("M1", "Edge configuración en segundo plano: Restaurada", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetEdgeBackgroundModeDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura sugerencias publicitarias y avisos promocionales de Windows 11.
        /// </summary>
        public async Task<bool> SetWindowsSuggestionsDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = disable ? 0 : 1;
                    SetRegistryDword(Registry.CurrentUser, ContentDeliveryPath, "SubscribedContent-338389Enabled", val);
                    SetRegistryDword(Registry.CurrentUser, ContentDeliveryPath, "SubscribedContent-338388Enabled", val);
                    SetRegistryDword(Registry.CurrentUser, ContentDeliveryPath, "SystemPaneSuggestionsEnabled", val);
                    SetRegistryDword(Registry.CurrentUser, ContentDeliveryPath, "SoftLandingEnabled", val);
                    TraceLogger.Log("M1", "Sugerencias y promociones Windows 11 " + (disable ? "bloqueadas" : "restauradas"), "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetWindowsSuggestionsDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura la telemetría de tecleo y escritura a mano.
        /// </summary>
        public async Task<bool> SetTypingTelemetryDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = disable ? 1 : 0;
                    SetRegistryDword(Registry.CurrentUser, InputPersonalizationPath, "RestrictImplicitInkCollection", val);
                    SetRegistryDword(Registry.CurrentUser, InputPersonalizationPath, "RestrictImplicitTextCollection", val);
                    TraceLogger.Log("M1", "Telemetría de tecleo y escritura " + (disable ? "desactivada" : "restaurada"), "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetTypingTelemetryDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Reinicia explorer.exe para aplicar los cambios visuales de la barra de tareas al instante.
        /// </summary>
        public async Task<bool> RestartExplorerAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName("explorer"))
                    {
                        try { p.Kill(); p.WaitForExit(3000); } catch { }
                        finally { p.Dispose(); }
                    }
                    System.Threading.Thread.Sleep(1500);

                    var alive = Process.GetProcessesByName("explorer");
                    bool running = alive.Length > 0;
                    foreach (var p in alive) p.Dispose();
                    if (!running)
                    {
                        Process.Start(new ProcessStartInfo { FileName = "explorer.exe", UseShellExecute = true });
                    }
                    TraceLogger.Log("M1", "Reinicio explorer.exe", "n/a", true, "Cambios visuales aplicados");
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "RestartExplorer", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva el intercambio de actualizaciones P2P en segundo plano (Delivery Optimization / DoSvc),
        /// forzando descarga exclusiva por HTTP desde Microsoft sin subir datos a otros equipos (WinUtil / Winhance).
        /// </summary>
        public async Task<bool> SetDeliveryOptimizationDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string doKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config";
                    if (disable)
                    {
                        SetRegistryDword(Registry.LocalMachine, doKey, "DODownloadMode", 0);
                        RunSc("config DoSvc start= demand");
                        RunSc("stop DoSvc");
                        TraceLogger.Log("M1", "Delivery Optimization P2P desactivado (Modo solo-HTTP)", "n/a", true);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, doKey, "DODownloadMode");
                        RunSc("config DoSvc start= auto");
                        TraceLogger.Log("M1", "Delivery Optimization P2P restaurado a fábrica", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetDeliveryOptimizationDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Optimiza servicios de fondo prescindibles (Mapas offline, Fax, Registro Remoto, diagsvc)
        /// pasándolos a inicio Manual o Deshabilitado (WinUtil / Scripts de usuario).
        /// </summary>
        public async Task<bool> SetBackgroundServicesOptimizedAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (disable)
                    {
                        RunSc("config MapsBroker start= demand");
                        RunSc("stop MapsBroker");
                        RunSc("config Fax start= disabled");
                        RunSc("stop Fax");
                        RunSc("config RemoteRegistry start= disabled");
                        RunSc("stop RemoteRegistry");
                        RunSc("config TabletInputService start= demand");
                        RunSc("config diagsvc start= demand");
                        TraceLogger.Log("M1", "Servicios en segundo plano prescindibles optimizados (Manual/Disabled)", "n/a", true);
                    }
                    else
                    {
                        RunSc("config MapsBroker start= auto");
                        RunSc("config TabletInputService start= demand");
                        RunSc("config diagsvc start= auto");
                        RunSc("config Fax start= demand");
                        RunSc("config RemoteRegistry start= disabled");
                        RunSc("stop RemoteRegistry");
                        TraceLogger.Log("M1", "Servicios en segundo plano restaurados a configuración de fábrica", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetBackgroundServicesOptimized", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Optimiza servicios de fondo y superposiciones de Xbox (XblAuthManager, XblGameSave, XboxGipSvc, XboxNetApiSvc, GameBar)
        /// pasándolos a inicio Manual (bajo demanda) para liberar RAM al arranque sin afectar los juegos instalados.
        /// </summary>
        public async Task<bool> SetXboxServicesOptimizedAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (disable)
                    {
                        RunSc("config XblAuthManager start= demand");
                        RunSc("stop XblAuthManager");
                        RunSc("config XblGameSave start= demand");
                        RunSc("stop XblGameSave");
                        RunSc("config XboxGipSvc start= demand");
                        RunSc("stop XboxGipSvc");
                        RunSc("config XboxNetApiSvc start= demand");
                        RunSc("stop XboxNetApiSvc");

                        const string gameBarKey = @"Software\Microsoft\GameBar";
                        SetRegistryDword(Registry.CurrentUser, gameBarKey, "UseNexusForGameBarEnabled", 0);
                        SetRegistryDword(Registry.CurrentUser, gameBarKey, "ShowStartupPanel", 0);

                        TraceLogger.Log("M1", "Servicios de Xbox configurados a inicio Manual / Bajo demanda", "n/a", true);
                    }
                    else
                    {
                        RunSc("config XblAuthManager start= demand");
                        RunSc("config XblGameSave start= demand");
                        RunSc("config XboxGipSvc start= demand");
                        RunSc("config XboxNetApiSvc start= demand");

                        const string gameBarKey = @"Software\Microsoft\GameBar";
                        DeleteRegistryValue(Registry.CurrentUser, gameBarKey, "UseNexusForGameBarEnabled");
                        DeleteRegistryValue(Registry.CurrentUser, gameBarKey, "ShowStartupPanel");

                        TraceLogger.Log("M1", "Servicios de Xbox restaurados a configuración estándar", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetXboxServicesOptimized", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura la búsqueda web de Bing y Cortana en el menú Inicio (WinUtil wsearchtelemetry).
        /// Evita el envío de pulsaciones de teclado a los servidores de Microsoft al buscar programas locales.
        /// </summary>
        public async Task<bool> SetBingSearchTelemetryDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string searchKey = @"Software\Microsoft\Windows\CurrentVersion\Search";
                    const string winSearchPolicy = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";

                    bool ok;
                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.CurrentUser, searchKey, "BingSearchEnabled", 0);
                        bool b2 = SetRegistryDword(Registry.CurrentUser, searchKey, "CortanaConsent", 0);
                        bool b3 = SetRegistryDword(Registry.LocalMachine, winSearchPolicy, "DisableWebSearch", 1);
                        bool b4 = SetRegistryDword(Registry.LocalMachine, winSearchPolicy, "ConnectedSearchUseWeb", 0);
                        ok = b1 || b3;
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.CurrentUser, searchKey, "BingSearchEnabled");
                        DeleteRegistryValue(Registry.CurrentUser, searchKey, "CortanaConsent");
                        DeleteRegistryValue(Registry.LocalMachine, winSearchPolicy, "DisableWebSearch");
                        DeleteRegistryValue(Registry.LocalMachine, winSearchPolicy, "ConnectedSearchUseWeb");
                        ok = true;
                    }

                    TraceLogger.Log("M1", "Búsqueda web en menú inicio (Bing) " + (disable ? "desactivada" : "restaurada"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetBingSearchTelemetryDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura el identificador de publicidad de Windows (WinUtil targetads).
        /// </summary>
        public async Task<bool> SetTargetAdsDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string adKey = @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo";
                    bool ok;
                    if (disable)
                    {
                        ok = SetRegistryDword(Registry.CurrentUser, adKey, "Enabled", 0);
                    }
                    else
                    {
                        ok = DeleteRegistryValue(Registry.CurrentUser, adKey, "Enabled");
                        if (!ok) ok = SetRegistryDword(Registry.CurrentUser, adKey, "Enabled", 1);
                    }
                    TraceLogger.Log("M1", "Identificador de publicidad " + (disable ? "desactivado" : "restaurado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetTargetAdsDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura la subida y sincronización de historial de actividades a la nube (WinUtil activityfeed / cloudsync).
        /// </summary>
        public async Task<bool> SetActivityHistoryDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string sysKey = @"SOFTWARE\Policies\Microsoft\Windows\System";
                    bool ok;
                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.LocalMachine, sysKey, "PublishUserActivities", 0);
                        bool b2 = SetRegistryDword(Registry.LocalMachine, sysKey, "UploadUserActivities", 0);
                        ok = b1 && b2;
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, sysKey, "PublishUserActivities");
                        DeleteRegistryValue(Registry.LocalMachine, sysKey, "UploadUserActivities");
                        ok = true;
                    }
                    TraceLogger.Log("M1", "Historial de actividades en la nube " + (disable ? "desactivado" : "restaurado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetActivityHistoryDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva las solicitudes invasivas de comentarios y feedback de Windows (WinUtil wfeedback).
        /// </summary>
        public async Task<bool> SetFeedbackNagDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string siufKey = @"Software\Microsoft\Siuf\Rules";
                    bool ok;
                    if (disable)
                    {
                        ok = SetRegistryDword(Registry.CurrentUser, siufKey, "NumberOfSIFInMonths", 0);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.CurrentUser, siufKey, "NumberOfSIFInMonths");
                        ok = true;
                    }
                    TraceLogger.Log("M1", "Avisos de comentarios y diagnósticos " + (disable ? "desactivados" : "restaurados"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetFeedbackNagDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura la asistencia y telemetría de IA en Bloc de Notas (WinUtil notepadrewrite).
        /// </summary>
        public async Task<bool> SetNotepadAiDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string npKey = @"Software\Microsoft\Notepad";
                    bool ok;
                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.CurrentUser, npKey, "EnableAIFeatures", 0);
                        bool b2 = SetRegistryDword(Registry.CurrentUser, npKey, "AllowAIEnhancements", 0);
                        ok = b1 || b2;
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.CurrentUser, npKey, "EnableAIFeatures");
                        DeleteRegistryValue(Registry.CurrentUser, npKey, "AllowAIEnhancements");
                        ok = true;
                    }
                    TraceLogger.Log("M1", "Funciones de IA en Bloc de Notas " + (disable ? "desactivadas" : "restauradas"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetNotepadAiDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura las funciones de IA generativa en Paint (Cocreator, Image Creator, Generative Fill, Generative Erase).
        /// </summary>
        public async Task<bool> SetPaintAiDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string paintPolicy = @"SOFTWARE\Policies\Microsoft\Windows\Paint";
                    const string paintUser = @"Software\Microsoft\Windows\CurrentVersion\Paint";
                    if (disable)
                    {
                        SetRegistryDword(Registry.LocalMachine, paintPolicy, "DisableImageCreator", 1);
                        SetRegistryDword(Registry.LocalMachine, paintPolicy, "DisableCocreator", 1);
                        SetRegistryDword(Registry.LocalMachine, paintPolicy, "DisableGenerativeFill", 1);
                        SetRegistryDword(Registry.LocalMachine, paintPolicy, "DisableGenerativeErase", 1);
                        SetRegistryDword(Registry.LocalMachine, paintPolicy, "DisableRemoveBackground", 1);

                        SetRegistryDword(Registry.CurrentUser, paintUser, "DisableImageCreator", 1);
                        SetRegistryDword(Registry.CurrentUser, paintUser, "DisableCocreator", 1);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, paintPolicy, "DisableImageCreator");
                        DeleteRegistryValue(Registry.LocalMachine, paintPolicy, "DisableCocreator");
                        DeleteRegistryValue(Registry.LocalMachine, paintPolicy, "DisableGenerativeFill");
                        DeleteRegistryValue(Registry.LocalMachine, paintPolicy, "DisableGenerativeErase");
                        DeleteRegistryValue(Registry.LocalMachine, paintPolicy, "DisableRemoveBackground");

                        DeleteRegistryValue(Registry.CurrentUser, paintUser, "DisableImageCreator");
                        DeleteRegistryValue(Registry.CurrentUser, paintUser, "DisableCocreator");
                    }

                    TraceLogger.Log("M1", "Funciones de IA en Paint (Cocreator, Generative Fill) " + (disable ? "desactivadas" : "restauradas a fábrica (directivas eliminadas)"), "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetPaintAiDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva la telemetría y el entrenamiento de IA en Microsoft Office / 365 Copilot (Word, Excel, OneNote).
        /// </summary>
        public async Task<bool> SetOfficeAiDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string officeTelem = @"software\policies\microsoft\office\common\clienttelemetry";
                    const string officePrivacy = @"software\policies\microsoft\office\16.0\common\privacy";
                    const string wordCopilot = @"software\policies\microsoft\office\16.0\word\copilot";
                    const string excelCopilot = @"software\policies\microsoft\office\16.0\excel\copilot";
                    const string onenoteCopilot = @"software\policies\microsoft\office\16.0\onenote\copilot";

                    if (disable)
                    {
                        SetRegistryDword(Registry.CurrentUser, officeTelem, "DisableTelemetry", 1);
                        SetRegistryDword(Registry.CurrentUser, officePrivacy, "optionalconnectedexperiencesenabled", 2);
                        SetRegistryDword(Registry.CurrentUser, officePrivacy, "controllerconnectedservicesenabled", 2);
                        SetRegistryDword(Registry.CurrentUser, wordCopilot, "EnableCopilot", 0);
                        SetRegistryDword(Registry.CurrentUser, excelCopilot, "EnableCopilot", 0);
                        SetRegistryDword(Registry.CurrentUser, onenoteCopilot, "EnableCopilot", 0);
                        TraceLogger.Log("M1", "Telemetría y entrenamiento de IA en Microsoft Office 365 desactivados", "n/a", true);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.CurrentUser, officeTelem, "DisableTelemetry");
                        DeleteRegistryValue(Registry.CurrentUser, officePrivacy, "optionalconnectedexperiencesenabled");
                        DeleteRegistryValue(Registry.CurrentUser, officePrivacy, "controllerconnectedservicesenabled");
                        DeleteRegistryValue(Registry.CurrentUser, wordCopilot, "EnableCopilot");
                        DeleteRegistryValue(Registry.CurrentUser, excelCopilot, "EnableCopilot");
                        DeleteRegistryValue(Registry.CurrentUser, onenoteCopilot, "EnableCopilot");
                        TraceLogger.Log("M1", "Configuración de IA en Microsoft Office 365 restaurada", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetOfficeAiDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva Click to Do, agentes de IA, conectores y el servicio en segundo plano Windows AI Fabric.
        /// </summary>
        public async Task<bool> SetClickToDoAndAgentConnectorsDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (disable)
                    {
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableClickToDo", 1);
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableSettingsAgent", 1);
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableAgentConnectors", 1);
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableAgentWorkspaces", 1);
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "DisableRemoteAgentConnectors", 1);
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "AllowRecallEnablement", 0);
                        SetRegistryDword(Registry.LocalMachine, AIPolicyPath, "TurnOffSavingSnapshots", 1);
                        SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedPath, "SetCopilotHardwareKey", 0);

                        RunSc("config WindowsAIFabricService start= disabled");
                        RunSc("stop WindowsAIFabricService");
                        TraceLogger.Log("M1", "Click to Do, Agentes de IA y Windows AI Fabric desactivados", "n/a", true);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "DisableClickToDo");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "DisableSettingsAgent");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "DisableAgentConnectors");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "DisableAgentWorkspaces");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "DisableRemoteAgentConnectors");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "AllowRecallEnablement");
                        DeleteRegistryValue(Registry.LocalMachine, AIPolicyPath, "TurnOffSavingSnapshots");
                        DeleteRegistryValue(Registry.CurrentUser, ExplorerAdvancedPath, "SetCopilotHardwareKey");

                        RunSc("config WindowsAIFabricService start= demand");
                        TraceLogger.Log("M1", "Agentes de IA y Windows AI Fabric restaurados a fábrica (directivas eliminadas)", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetClickToDoAndAgentConnectorsDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Bloquea la telemetría oculta de aplicaciones de terceros (NVIDIA, Adobe, Visual Studio Code, PowerShell y CCleaner).
        /// </summary>
        public async Task<bool> SetThirdPartyTelemetryDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 1. PowerShell Telemetry
                    try
                    {
                        Environment.SetEnvironmentVariable("POWERSHELL_TELEMETRY_OPTOUT", disable ? "1" : null, EnvironmentVariableTarget.Machine);
                        Environment.SetEnvironmentVariable("POWERSHELL_TELEMETRY_OPTOUT", disable ? "1" : null, EnvironmentVariableTarget.User);
                    }
                    catch { }

                    // 2. Visual Studio Code Telemetry
                    try
                    {
                        Environment.SetEnvironmentVariable("VSCODE_TELEMETRY_OPTOUT", disable ? "1" : null, EnvironmentVariableTarget.Machine);
                    }
                    catch { }

                    // 3. NVIDIA Telemetry
                    try
                    {
                        if (disable)
                        {
                            RunSc("config NvTelemetryContainer start= disabled");
                            RunSc("stop NvTelemetryContainer");
                            RunSchTasks(@"\NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}", "/Disable");
                            RunSchTasks(@"\NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}", "/Disable");
                            RunSchTasks(@"\NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8}", "/Disable");
                        }
                        else
                        {
                            RunSc("config NvTelemetryContainer start= auto");
                            RunSc("start NvTelemetryContainer");
                        }
                    }
                    catch { }

                    // 4. Adobe Telemetry & Updates
                    try
                    {
                        if (disable)
                        {
                            RunSc("config AdobeARMservice start= disabled");
                            RunSc("stop AdobeARMservice");
                            RunSchTasks(@"\Adobe Acrobat Update Task", "/Disable");
                            RunSchTasks(@"\AdobeGCInvoker-1.0", "/Disable");
                        }
                        else
                        {
                            RunSc("config AdobeARMservice start= demand");
                        }
                    }
                    catch { }

                    // 5. CCleaner Telemetry
                    try
                    {
                        const string ccKey = @"Software\Piriform\CCleaner";
                        int ccVal = disable ? 0 : 1;
                        SetRegistryDword(Registry.CurrentUser, ccKey, "Monitoring", ccVal);
                        SetRegistryDword(Registry.CurrentUser, ccKey, "SystemMonitoring", ccVal);
                        SetRegistryDword(Registry.CurrentUser, ccKey, "CheckForUpdates", ccVal);
                        SetRegistryDword(Registry.CurrentUser, ccKey, "UpdateCheck", ccVal);
                        SetRegistryDword(Registry.CurrentUser, ccKey, "DataCollection", ccVal);
                    }
                    catch { }

                    TraceLogger.Log("M1", "Telemetría de terceros (NVIDIA, Adobe, VS Code, PowerShell, CCleaner) " + (disable ? "bloqueada" : "restaurada"), "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetThirdPartyTelemetryDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Evita que Windows 11 encripte automáticamente unidades con BitLocker al reinstalar o iniciar el SO.
        /// </summary>
        public async Task<bool> SetBitLockerAutoEncryptionPreventedAsync(bool prevent)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string bitlockerKey = @"SYSTEM\CurrentControlSet\Control\BitLocker";
                    bool ok = prevent
                        ? SetRegistryDword(Registry.LocalMachine, bitlockerKey, "PreventDeviceEncryption", 1)
                        : DeleteRegistryValue(Registry.LocalMachine, bitlockerKey, "PreventDeviceEncryption");

                    TraceLogger.Log("M1", "Cifrado automático de BitLocker " + (prevent ? "bloqueado (PreventDeviceEncryption=1)" : "restaurado a fábrica (directiva eliminada)"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetBitLockerAutoEncryptionPrevented", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva la tabla binaria de la plataforma Windows (WPBT) para evitar que la BIOS/UEFI inyecte bloatware o ejecutables de fabricantes.
        /// </summary>
        public async Task<bool> SetWpbtExecutionDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string smKey = @"SYSTEM\CurrentControlSet\Control\Session Manager";
                    bool ok = disable
                        ? SetRegistryDword(Registry.LocalMachine, smKey, "DisableEngine", 1)
                        : DeleteRegistryValue(Registry.LocalMachine, smKey, "DisableEngine");

                    TraceLogger.Log("M1", "Inyección de ejecutables UEFI (WPBT) " + (disable ? "desactivada" : "restaurada a fábrica (directiva eliminada)"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetWpbtExecutionDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva WiFi-Sense (compartir contraseñas de red con contactos y conectarse a hotspots sugeridos).
        /// </summary>
        public async Task<bool> SetWiFiSenseDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string wifiKey = @"Software\Microsoft\PolicyManager\default\WiFi";
                    bool ok;
                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.LocalMachine, wifiKey + @"\AllowWiFiHotSpotReporting", "Value", 0);
                        bool b2 = SetRegistryDword(Registry.LocalMachine, wifiKey + @"\AllowAutoConnectToWiFiSenseHotspots", "Value", 0);
                        ok = b1 || b2;
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, wifiKey + @"\AllowWiFiHotSpotReporting", "Value");
                        DeleteRegistryValue(Registry.LocalMachine, wifiKey + @"\AllowAutoConnectToWiFiSenseHotspots", "Value");
                        ok = true;
                    }
                    TraceLogger.Log("M1", "WiFi-Sense (compartir contraseñas de Wi-Fi) " + (disable ? "desactivado" : "restaurado a fábrica"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetWiFiSenseDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Restringe los permisos globales de aplicaciones para acceder a cámara, micrófono, ubicación, contactos y diagnósticos.
        /// </summary>
        public async Task<bool> SetAppPermissionsRestrictedAsync(bool restrict)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string privacyKey = @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy";
                    // 2 = Force Deny, 0 = User in control (default)
                    int val = restrict ? 2 : 0;

                    if (restrict)
                    {
                        SetRegistryDword(Registry.LocalMachine, privacyKey, "LetAppsAccessLocation", val);
                        SetRegistryDword(Registry.LocalMachine, privacyKey, "LetAppsAccessCamera", val);
                        SetRegistryDword(Registry.LocalMachine, privacyKey, "LetAppsAccessMicrophone", val);
                        SetRegistryDword(Registry.LocalMachine, privacyKey, "LetAppsAccessAccountInfo", val);
                        SetRegistryDword(Registry.LocalMachine, privacyKey, "LetAppsAccessDiagnosticsInfo", val);
                        SetRegistryDword(Registry.LocalMachine, privacyKey, "LetAppsAccessMotion", val);
                        TraceLogger.Log("M1", "Permisos intrusivos de aplicaciones (Ubicación, Cámara, Micrófono, Diagnóstico) restringidos", "n/a", true);
                    }
                    else
                    {
                        DeleteRegistryValue(Registry.LocalMachine, privacyKey, "LetAppsAccessLocation");
                        DeleteRegistryValue(Registry.LocalMachine, privacyKey, "LetAppsAccessCamera");
                        DeleteRegistryValue(Registry.LocalMachine, privacyKey, "LetAppsAccessMicrophone");
                        DeleteRegistryValue(Registry.LocalMachine, privacyKey, "LetAppsAccessAccountInfo");
                        DeleteRegistryValue(Registry.LocalMachine, privacyKey, "LetAppsAccessDiagnosticsInfo");
                        DeleteRegistryValue(Registry.LocalMachine, privacyKey, "LetAppsAccessMotion");
                        TraceLogger.Log("M1", "Permisos de aplicaciones restaurados a control del usuario", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetAppPermissionsRestricted", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva el controlador UCPD (UserChoice Protection Driver) y su tarea asociada para permitir
        /// que el usuario cambie el navegador predeterminado y manejadores sin bloqueos forzados de Windows 11.
        /// Inspirado en la función de desbloqueo de APBOptimizer (WinUtil).
        /// </summary>
        public async Task<bool> SetUcpdDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string ucpdKey = @"SYSTEM\CurrentControlSet\Services\UCPD";
                    if (disable)
                    {
                        if (SettingsStore.OriginalUcpd == -1)
                        {
                            int currentVal = GetRegistryDwordInt(Registry.LocalMachine, ucpdKey, "Start", 1);
                            SettingsStore.OriginalUcpd = currentVal >= 0 ? currentVal : 1;
                            SettingsStore.Save();
                        }

                        // Start = 4 (Disabled)
                        bool ok = SetRegistryDword(Registry.LocalMachine, ucpdKey, "Start", 4);
                        PsUtil.Run("schtasks.exe", "/change /tn \"\\Microsoft\\Windows\\AppxDeploymentClient\\UCPD velocity\" /disable", 5000);
                        TraceLogger.Log("M1", "Driver UCPD (UserChoice Protection Driver) desactivado", "n/a", ok,
                            "Permite el cambio libre de navegador y manejadores sin bloqueos de Microsoft");
                        return ok;
                    }
                    else
                    {
                        int orig = SettingsStore.OriginalUcpd >= 0 ? SettingsStore.OriginalUcpd : 1;
                        bool ok = SetRegistryDword(Registry.LocalMachine, ucpdKey, "Start", orig);
                        PsUtil.Run("schtasks.exe", "/change /tn \"\\Microsoft\\Windows\\AppxDeploymentClient\\UCPD velocity\" /enable", 5000);
                        TraceLogger.Log("M1", "Driver UCPD restaurado a configuración original", "n/a", ok);
                        return ok;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetUcpdDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Configura una directiva inteligente de Windows Update: pospone las actualizaciones de características
        /// (Feature Updates) inestables por 365 días manteniendo los parches de seguridad acumulativos automáticos,
        /// y evita reinicios automáticos molestos con usuarios conectados.
        /// </summary>
        public async Task<bool> SetSecurityUpdatesOnlyAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string auKey = WindowsUpdatePolicyPath + @"\AU";
                    if (enable)
                    {
                        if (SettingsStore.OriginalFeatureUpdateDefer == -1)
                        {
                            int cur = GetRegistryDwordInt(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdates", 0);
                            SettingsStore.OriginalFeatureUpdateDefer = cur >= 0 ? cur : 0;
                            SettingsStore.Save();
                        }

                        SetRegistryDword(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdates", 1);
                        SetRegistryDword(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdatesPeriodInDays", 365);
                        SetRegistryDword(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferQualityUpdates", 0);
                        SetRegistryDword(Registry.LocalMachine, auKey, "NoAutoRebootWithLoggedOnUsers", 1);

                        TraceLogger.Log("M1", "Directiva de Actualizaciones Seguras aplicada", "n/a", true,
                            "Feature Updates pospuestas 365 días; parches de seguridad activos sin reinicios forzados");
                        return true;
                    }
                    else
                    {
                        if (SettingsStore.OriginalFeatureUpdateDefer == 1)
                        {
                            SetRegistryDword(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdates", 1);
                        }
                        else
                        {
                            DeleteRegistryValue(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdates");
                            DeleteRegistryValue(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferFeatureUpdatesPeriodInDays");
                            DeleteRegistryValue(Registry.LocalMachine, WindowsUpdatePolicyPath, "DeferQualityUpdates");
                            DeleteRegistryValue(Registry.LocalMachine, auKey, "NoAutoRebootWithLoggedOnUsers");
                        }
                        TraceLogger.Log("M1", "Directiva de Windows Update restaurada a fábrica", "n/a", true);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M1", "SetSecurityUpdatesOnly", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Restablece todas las directivas de IA y telemetría a sus valores predeterminados de Windows.
        /// </summary>
        public async Task<bool> RestoreAllDefaultsAsync()
        {
            bool ok = true;
            ok &= await SetCopilotDisabledAsync(false);
            ok &= await SetRecallDisabledAsync(false);
            ok &= await SetTelemetryDisabledAsync(false);
            ok &= await SetWidgetsDisabledAsync(false);
            ok &= await SetDeliveryOptimizationDisabledAsync(false);
            ok &= await SetBackgroundServicesOptimizedAsync(false);
            ok &= await SetEdgeBackgroundModeDisabledAsync(false);
            ok &= await SetWindowsSuggestionsDisabledAsync(false);
            ok &= await SetTypingTelemetryDisabledAsync(false);
            ok &= await SetBingSearchTelemetryDisabledAsync(false);
            ok &= await SetTargetAdsDisabledAsync(false);
            ok &= await SetActivityHistoryDisabledAsync(false);
            ok &= await SetFeedbackNagDisabledAsync(false);
            ok &= await SetNotepadAiDisabledAsync(false);
            ok &= await SetPaintAiDisabledAsync(false);
            ok &= await SetOfficeAiDisabledAsync(false);
            ok &= await SetClickToDoAndAgentConnectorsDisabledAsync(false);
            ok &= await SetThirdPartyTelemetryDisabledAsync(false);
            ok &= await SetBitLockerAutoEncryptionPreventedAsync(false);
            ok &= await SetWpbtExecutionDisabledAsync(false);
            ok &= await SetWiFiSenseDisabledAsync(false);
            ok &= await SetAppPermissionsRestrictedAsync(false);
            ok &= await SetXboxServicesOptimizedAsync(false);
            ok &= await SetUcpdDisabledAsync(false);
            ok &= await SetSecurityUpdatesOnlyAsync(false);
            await RestartExplorerAsync();
            return ok;
        }

        // --- Métodos de Apoyo ---

        private static RegistryKey OpenBaseHive(RegistryKey root)
        {
            var hive = (root == Registry.LocalMachine) ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
            var view = Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default;
            return RegistryKey.OpenBaseKey(hive, view);
        }

        private static bool CheckRegistryDword(RegistryKey root, string subKey, string valueName, int expectedValue)
        {
            try
            {
                using (var baseKey = OpenBaseHive(root))
                using (var key = baseKey.OpenSubKey(subKey))
                {
                    if (key != null)
                    {
                        var val = key.GetValue(valueName);
                        if (val is int intVal && intVal == expectedValue) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool DeleteRegistryValue(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (var baseKey = OpenBaseHive(root))
                using (var key = baseKey.OpenSubKey(subKey, true))
                {
                    if (key != null)
                    {
                        key.DeleteValue(valueName, false);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool SetRegistryDword(RegistryKey root, string subKey, string valueName, int value)
        {
            // 1. Intentar abrir o crear la clave usando la vista nativa de 64 bits de Windows
            try
            {
                using (var baseKey = OpenBaseHive(root))
                {
                    using (var key = baseKey.OpenSubKey(subKey, true))
                    {
                        if (key != null)
                        {
                            key.SetValue(valueName, value, RegistryValueKind.DWord);
                            return true;
                        }
                    }

                    using (var key = baseKey.CreateSubKey(subKey, RegistryKeyPermissionCheck.ReadWriteSubTree))
                    {
                        if (key != null)
                        {
                            key.SetValue(valueName, value, RegistryValueKind.DWord);
                            return true;
                        }
                    }
                }
            }
            catch { }

            // 2. Respaldo vía PowerShell 64-bit con privilegios si .NET directo es filtrado por directivas
            try
            {
                string hive = root == Registry.LocalMachine ? "HKLM" : "HKCU";
                string script = string.Format(@"
                    try {{
                        $p = '{0}:\{1}'
                        if (!(Test-Path $p)) {{ New-Item -Path $p -Force -ErrorAction SilentlyContinue | Out-Null }}
                        Set-ItemProperty -Path $p -Name '{2}' -Value {3} -Type DWord -Force -ErrorAction SilentlyContinue
                        Write-Output 'OK'
                    }} catch {{}}
                ", hive, subKey, valueName, value);

                var procRes = PsUtil.RunPs(script, 15000);
                if (procRes.Success && procRes.StdOut.Contains("OK"))
                {
                    return true;
                }
            }
            catch { }

            return false;
        }

        private static string GetRegistryDwordStr(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (var baseKey = OpenBaseHive(root))
                using (var key = baseKey.OpenSubKey(subKey))
                {
                    return key?.GetValue(valueName)?.ToString() ?? "(no definido)";
                }
            }
            catch { return "(error)"; }
        }

        private static int GetRegistryDwordInt(RegistryKey root, string subKey, string valueName, int defaultValue = -1)
        {
            try
            {
                using (var baseKey = OpenBaseHive(root))
                using (var key = baseKey.OpenSubKey(subKey))
                {
                    var val = key?.GetValue(valueName);
                    if (val is int i) return i;
                    if (val != null && int.TryParse(val.ToString(), out int parsed)) return parsed;
                }
            }
            catch { }
            return defaultValue;
        }

        private static bool IsServiceDisabled(string serviceName)
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName))
                {
                    if (key != null)
                    {
                        var startVal = key.GetValue("Start");
                        if (startVal is int s && s == 4) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static ProcessResult RunSc(string arguments)
        {
            try
            {
                return PsUtil.Run("sc.exe", arguments, 6000);
            }
            catch
            {
                return new ProcessResult { ExitCode = -1 };
            }
        }

        private static void RunSchTasks(string taskName, string action)
        {
            try
            {
                PsUtil.Run("schtasks.exe", string.Format("/Change /TN \"{0}\" {1}", taskName, action), 6000);
            }
            catch { }
        }
    }
}
