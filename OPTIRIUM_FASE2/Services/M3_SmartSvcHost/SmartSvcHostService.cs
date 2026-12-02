using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.Services.M3_SmartSvcHost
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public class MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
        public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
    }

    public class SvcHostStatus
    {
        public double TotalRamGB { get; set; }
        public double AvailableRamGB { get; set; }
        public uint MemoryLoadPercent { get; set; }
        public uint CurrentThresholdKB { get; set; }
        public uint RecommendedThresholdKB { get; set; }
        public bool IsOptimized { get; set; }
        public int SvcHostProcessCount { get; set; }

        public string WindowsDisplayVersion { get; set; } = string.Empty;
        public string WindowsBuildNumber { get; set; } = string.Empty;
        public bool IsCompatibleBuild { get; set; }

        public bool IsUltimatePowerPlanActive { get; set; }
        public bool IsGameDvrDisabled { get; set; }
        public bool IsTransparencyDisabled { get; set; }
    }

    /// <summary>
    /// Módulo M3 - Algoritmo Adaptativo Smart SvcHost.
    /// Detecta la memoria RAM física en tiempo real mediante GlobalMemoryStatusEx
    /// y reconfigura SvcHostSplitThresholdInKB de forma proporcional a la memoria instalada.
    /// </summary>
    public class SmartSvcHostService
    {
        private const string ControlKeyPath        = @"SYSTEM\CurrentControlSet\Control";
        private const string WinVerKeyPath         = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        private const string ValueName             = "SvcHostSplitThresholdInKB";
        private const string GameConfigStorePath   = @"System\GameConfigStore";
        private const string GameDvrPolicyPath     = @"SOFTWARE\Policies\Microsoft\Windows\GameDVR";
        private const string PersonalizePath       = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        /// <summary>Valor por defecto de Windows 10/11: 3670016 KB (~3.5 GB).</summary>
        public const uint WindowsDefaultThresholdKB = 3670016;

        public const string UltimatePerformanceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        public const string BalancedPerformanceGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        /// <summary>
        /// Calcula el umbral adaptativo en KB según la memoria física real instalada en el dispositivo.
        /// Redondea al tamaño de RAM del equipo (4 GB, 8 GB, 12 GB, 16 GB, 32 GB, etc.).
        /// Al fijar el umbral al total de RAM física, el Service Control Manager (SCM) de Windows
        /// evalúa (RAM_instalada <= SvcHostSplitThresholdInKB) y consolida los servicios en procesos compartidos.
        /// </summary>
        public static uint CalculateRecommendedThresholdKB(double totalRamGb)
        {
            // Detectar la RAM física del equipo redondeando al valor entero comercial (p. ej. 7.73 GB en laptop -> 8 GB)
            // CEILING: ullTotalPhys es la RAM utilizable (p. ej. 7.4 GB en un equipo de 8 GB). Round() daria 7 GB (< RAM real)
            // y el SCM no agruparia los servicios. El umbral debe ser >= RAM fisica detectada.
            double detectedGb = Math.Max(2.0, Math.Ceiling(totalRamGb));
            return (uint)(detectedGb * 1024 * 1024);
        }

        /// <summary>
        /// Obtiene el estado de RAM física, umbral actual de SvcHost y recuento de procesos en vivo.
        /// </summary>
        public async Task<SvcHostStatus> GetStatusAsync()
        {
            return await Task.Run(() =>
            {
                var status = new SvcHostStatus();

                var mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem))
                {
                    status.TotalRamGB        = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    status.AvailableRamGB    = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
                    status.MemoryLoadPercent = mem.dwMemoryLoad;
                }

                status.CurrentThresholdKB     = GetCurrentThreshold();
                status.RecommendedThresholdKB = CalculateRecommendedThresholdKB(status.TotalRamGB);
                status.IsOptimized            = status.CurrentThresholdKB >= status.RecommendedThresholdKB;

                try
                {
                    var procs = Process.GetProcessesByName("svchost");
                    status.SvcHostProcessCount = procs.Length;
                    foreach (var p in procs) p.Dispose();
                }
                catch { status.SvcHostProcessCount = 0; }

                ReadWindowsBuildVersion(status);
                status.IsUltimatePowerPlanActive = CheckIfUltimatePlanActive();
                status.IsGameDvrDisabled = CheckGameDvrDisabled();
                status.IsTransparencyDisabled = CheckTransparencyDisabled();

                return status;
            });
        }

        public static void EnsureOriginalBaselineRecorded()
        {
            if (!SettingsStore.HasBaselineSaved)
            {
                uint current = GetCurrentThreshold();
                // Si el umbral actual es mayor que el de fábrica de Windows (3.5 GB = 3670016 KB), la máquina ya tenía optimización previa
                SettingsStore.OriginalSvcHostThresholdKB = (current > WindowsDefaultThresholdKB) ? WindowsDefaultThresholdKB : current;

                string activeScheme = GetActivePowerSchemeGuid();
                if (!string.IsNullOrEmpty(activeScheme))
                {
                    // Si el esquema activo ya es Ultimate, el original por defecto de Windows es Equilibrado
                    if (activeScheme.Equals(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(SettingsStore.DuplicatedUltimatePlanGuid) && activeScheme.Equals(SettingsStore.DuplicatedUltimatePlanGuid, StringComparison.OrdinalIgnoreCase)))
                    {
                        SettingsStore.OriginalPowerSchemeGuid = BalancedPerformanceGuid;
                    }
                    else
                    {
                        SettingsStore.OriginalPowerSchemeGuid = activeScheme;
                    }
                }
                else
                {
                    SettingsStore.OriginalPowerSchemeGuid = BalancedPerformanceGuid;
                }

                // Capturar valores reales de usuario para que el rollback devuelva el sistema a como estaba exactamente.
                int rawDvr = ReadRegistryDwordOrMinusOne(Registry.CurrentUser, GameConfigStorePath, "GameDVR_Enabled");
                SettingsStore.OriginalGameDvrEnabled = (rawDvr >= 0) ? rawDvr : 1;

                int rawTrans = ReadRegistryDwordOrMinusOne(Registry.CurrentUser, PersonalizePath, "EnableTransparency");
                SettingsStore.OriginalTransparencyEnabled = (rawTrans >= 0) ? rawTrans : 1;

                // Captura fiel de directivas del sistema.
                // Si el sistema pertenece a un dominio empresarial o tiene directivas corporativas activas,
                // se preservan sus valores originales sin alterarlos para no borrar GPOs legítimas al revertir.
                int rawConsumer = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures");
                int rawGameDvr = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, GameDvrPolicyPath, "AllowGameDVR");
                int rawTelem = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry");

                bool isDomainJoined = IsDomainJoined();

                if (isDomainJoined)
                {
                    // En entornos corporativos/dominio, respetar la GPO preexistente sin forzar eliminación
                    SettingsStore.OriginalConsumerFeaturesPolicy = rawConsumer;
                    SettingsStore.OriginalGameDvrPolicy = rawGameDvr;
                    SettingsStore.OriginalTelemetryPolicy = rawTelem;
                }
                else
                {
                    // En estaciones de trabajo de laboratorio, normalizar directivas previamente modificadas
                    SettingsStore.OriginalConsumerFeaturesPolicy = (rawConsumer == 1) ? -1 : rawConsumer;
                    SettingsStore.OriginalGameDvrPolicy = (rawGameDvr == 0) ? -1 : rawGameDvr;
                    SettingsStore.OriginalTelemetryPolicy = (rawTelem == 0) ? -1 : rawTelem;
                }

                // Captura fiel de estado original de Gaming, Rendimiento y VBS
                SettingsStore.OriginalHagsMode = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
                int rawGameMode = ReadRegistryDwordOrMinusOne(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled");
                SettingsStore.OriginalGameMode = (rawGameMode >= 0) ? rawGameMode : 1;

                int rawHibernate = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled");
                SettingsStore.OriginalHibernate = (rawHibernate >= 0) ? rawHibernate : 1;

                int rawPrefetch = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher");
                SettingsStore.OriginalPrefetcher = (rawPrefetch >= 0) ? rawPrefetch : 3;

                SettingsStore.OriginalVbs = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity");
                SettingsStore.OriginalHvci = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
                SettingsStore.OriginalSysMain = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\SysMain", "Start");
                SettingsStore.OriginalWindowedOpt = ReadWindowedOptBaseline();
                SettingsStore.OriginalMpo = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode");

                SettingsStore.HasBaselineSaved = true;
                SettingsStore.Save();
                TraceLogger.Log("M3", "Línea base del sistema capturada inmediatamente antes de aplicar optimizaciones", "n/a", true,
                    string.Format("Threshold={0} KB, PowerGuid={1}", SettingsStore.OriginalSvcHostThresholdKB, SettingsStore.OriginalPowerSchemeGuid));
            }
        }

        // DirectXUserGlobalSettings es una cadena ("SwapEffectUpgradeEnable=1;VRROptimizeEnable=0;"): se guarda solo el estado del indicador.
        // 1 = activado, 0 = desactivado, -1 = el indicador no existia.
        private static int ReadWindowedOptBaseline()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    object v = (k != null) ? k.GetValue("DirectXUserGlobalSettings") : null;
                    if (v is int) return (int)v;
                    string str = v as string;
                    if (str != null)
                    {
                        if (str.Contains("SwapEffectUpgradeEnable=1")) return 1;
                        if (str.Contains("SwapEffectUpgradeEnable=0")) return 0;
                    }
                }
            }
            catch { }
            return -1;
        }

        private static int ReadRegistryDwordOrMinusOne(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (var key = root.OpenSubKey(subKey))
                {
                    if (key != null)
                    {
                        var v = key.GetValue(valueName);
                        if (v is int i) return i;
                    }
                }
            }
            catch { }
            return -1;
        }

        private static bool IsDomainJoined()
        {
            try
            {
                // 1. Dominio de red en configuración TCP/IP
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters"))
                {
                    if (key != null)
                    {
                        var dom = key.GetValue("Domain") as string;
                        var nvDom = key.GetValue("Nv Domain") as string;
                        if (!string.IsNullOrEmpty(dom) || !string.IsNullOrEmpty(nvDom)) return true;
                    }
                }

                // 2. Dominio DNS de la máquina
                string dnsDomain = System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().DomainName;
                if (!string.IsNullOrEmpty(dnsDomain)) return true;

                // 3. Usuario conectado con cuenta de dominio
                return !string.Equals(Environment.UserDomainName, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        /// <summary>
        /// Aplica el umbral adaptativo SvcHostSplitThresholdInKB en el Registro de Windows.
        /// Si targetThresholdKB es 0 o null, calcula el umbral según la RAM física real.
        /// </summary>
        public async Task<bool> ApplyOptimizedThresholdAsync(uint? customThresholdKB = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    uint targetThreshold;
                    if (customThresholdKB.HasValue && customThresholdKB.Value > 0)
                    {
                        targetThreshold = customThresholdKB.Value;
                    }
                    else
                    {
                        var mem = new MEMORYSTATUSEX();
                        double ramGb = 8.0;
                        if (GlobalMemoryStatusEx(mem))
                        {
                            ramGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                        }
                        targetThreshold = CalculateRecommendedThresholdKB(ramGb);
                    }

                    uint prev = GetCurrentThreshold();
                    EnsureOriginalBaselineRecorded();

                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default))
                    using (var key = baseKey.OpenSubKey(ControlKeyPath, true))
                    {
                        if (key == null)
                        {
                            TraceLogger.Log("M3", "Error de acceso HKLM ControlKeyPath", "n/a", false, "Permisos insuficientes");
                            return false;
                        }
                        key.SetValue(ValueName, unchecked((int)targetThreshold), RegistryValueKind.DWord);
                    }

                    TraceLogger.Log("M3",
                        string.Format("SvcHostSplitThresholdInKB={0} KB (agrupación adaptativa)", targetThreshold),
                        string.Format("{0} KB", prev), true, "Valor previo registrado para Rollback auditable");
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "ApplyOptimizedThreshold", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Restaura el umbral de fábrica de Windows o el valor guardado previamente en la línea base.
        /// </summary>
        public async Task<bool> RestoreDefaultThresholdAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    uint target = SettingsStore.HasBaselineSaved && SettingsStore.OriginalSvcHostThresholdKB > 0
                        ? SettingsStore.OriginalSvcHostThresholdKB
                        : WindowsDefaultThresholdKB;

                    uint prev = GetCurrentThreshold();
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default))
                    using (var key = baseKey.OpenSubKey(ControlKeyPath, true))
                    {
                        if (key == null) return false;
                        key.SetValue(ValueName, unchecked((int)target), RegistryValueKind.DWord);
                    }

                    TraceLogger.Log("M3",
                        string.Format("SvcHostSplitThresholdInKB restaurado a {0} KB", target),
                        string.Format("{0} KB", prev), true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "RestoreDefaultThreshold", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Activa el plan de energía Máximo Rendimiento o restaura el plan previo guardado del usuario.
        /// </summary>
        public async Task<bool> SetUltimatePerformancePowerPlanAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (enable)
                    {
                        EnsureOriginalBaselineRecorded();

                        // Guardar el plan actual antes de cambiar
                        string currentGuid = GetActivePowerSchemeGuid();
                        if (!string.IsNullOrEmpty(currentGuid) &&
                            !currentGuid.Equals(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase) &&
                            !(!string.IsNullOrEmpty(SettingsStore.DuplicatedUltimatePlanGuid) &&
                              currentGuid.Equals(SettingsStore.DuplicatedUltimatePlanGuid, StringComparison.OrdinalIgnoreCase)))
                        {
                            SettingsStore.OriginalPowerSchemeGuid = currentGuid;
                            SettingsStore.Save();
                        }

                        string guid = FindUltimatePlanGuid();
                        if (guid == null)
                        {
                            var dupRes = PsUtil.Run("powercfg.exe", "-duplicatescheme " + UltimatePerformanceGuid);
                            var m = Regex.Match(dupRes.StdOut, @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}");
                            if (m.Success)
                            {
                                guid = m.Value;
                                SettingsStore.DuplicatedUltimatePlanGuid = guid;
                                SettingsStore.Save();
                            }
                        }

                        if (guid == null)
                        {
                            TraceLogger.Log("M3", "Plan Máximo Rendimiento no disponible o restringido en este equipo", "n/a", false);
                            return false;
                        }

                        var setRes = PsUtil.Run("powercfg.exe", "/setactive " + guid);
                        TraceLogger.Log("M3", "Plan Máximo Rendimiento activado (" + guid + ")", "n/a", setRes.Success);
                        return setRes.Success;
                    }
                    else
                    {
                        string restoreGuid = !string.IsNullOrEmpty(SettingsStore.OriginalPowerSchemeGuid)
                            ? SettingsStore.OriginalPowerSchemeGuid
                            : BalancedPerformanceGuid;

                        var res = PsUtil.Run("powercfg.exe", "/setactive " + restoreGuid);
                        TraceLogger.Log("M3", "Plan de energía restaurado a (" + restoreGuid + ")", "n/a", res.Success);
                        return res.Success;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetUltimatePerformancePowerPlan", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura GameDVR según preferencias del usuario.
        /// </summary>
        public async Task<bool> SetGameDvrDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (disable)
                    {
                        bool ok1 = SetRegistryDword(Registry.CurrentUser, GameConfigStorePath, "GameDVR_Enabled", 0);
                        bool ok2 = SetRegistryDword(Registry.LocalMachine, GameDvrPolicyPath, "AllowGameDVR", 0);
                        TraceLogger.Log("M3", "GameDVR en segundo plano desactivado", "n/a", ok1 || ok2);
                        return ok1 || ok2;
                    }
                    else
                    {
                        int orig = SettingsStore.HasBaselineSaved ? SettingsStore.OriginalGameDvrEnabled : 1;
                        SetRegistryDword(Registry.CurrentUser, GameConfigStorePath, "GameDVR_Enabled", orig);

                        if (SettingsStore.OriginalGameDvrPolicy >= 0)
                        {
                            SetRegistryDword(Registry.LocalMachine, GameDvrPolicyPath, "AllowGameDVR", SettingsStore.OriginalGameDvrPolicy);
                        }
                        else
                        {
                            DeleteRegistryValue(Registry.LocalMachine, GameDvrPolicyPath, "AllowGameDVR");
                        }

                        TraceLogger.Log("M3", "GameDVR restaurado a valor previo", "n/a", true);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetGameDvrDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o activa efectos de transparencia de Windows 11 para ahorrar memoria de video (VRAM).
        /// </summary>
        public async Task<bool> SetTransparencyDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = disable ? 0 : (SettingsStore.HasBaselineSaved ? SettingsStore.OriginalTransparencyEnabled : 1);
                    bool ok = SetRegistryDword(Registry.CurrentUser, PersonalizePath, "EnableTransparency", val);
                    TraceLogger.Log("M3", "Efectos de transparencia " + (disable ? "desactivados (ahorro VRAM)" : "restaurados"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetTransparencyDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Habilita o deshabilita la opción nativa de Windows 11 'Finalizar tarea' en el clic derecho de la barra de tareas (WinUtil endtask).
        /// </summary>
        public async Task<bool> SetTaskbarEndTaskEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings";
                    bool ok = SetRegistryDword(Registry.CurrentUser, keyPath, "TaskbarEndTask", enable ? 1 : 0);
                    TraceLogger.Log("M3", "Opción 'Finalizar tarea' en barra de tareas " + (enable ? "habilitada" : "restaurada"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetTaskbarEndTaskEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Muestra u oculta las extensiones de archivos para mayor seguridad contra archivos maliciosos camuflados (WinUtil filextensions).
        /// </summary>
        public async Task<bool> SetShowFileExtensionsAsync(bool show)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
                    bool ok = SetRegistryDword(Registry.CurrentUser, keyPath, "HideFileExt", show ? 0 : 1);
                    TraceLogger.Log("M3", "Mostrar extensiones de archivos " + (show ? "activado" : "restaurado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetShowFileExtensions", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Reduce el retardo de apertura de menús en Windows (WinUtil mousedelay).
        /// </summary>
        public async Task<bool> SetMenuDelayOptimizedAsync(bool optimize)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                    {
                        if (key != null)
                        {
                            key.SetValue("MenuShowDelay", optimize ? "0" : "400", RegistryValueKind.String);
                            TraceLogger.Log("M3", "Retardo de menús " + (optimize ? "optimizado a 0 ms" : "restaurado a 400 ms"), "n/a", true);
                            return true;
                        }
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetMenuDelayOptimized", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        // --- Métodos de Apoyo ---

        public static uint GetCurrentThreshold()
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default))
                using (var key = baseKey.OpenSubKey(ControlKeyPath))
                {
                    if (key != null)
                    {
                        var val = key.GetValue(ValueName);
                        if (val is int intVal) return unchecked((uint)intVal);
                    }
                }
            }
            catch { }
            return WindowsDefaultThresholdKB;
        }

        /// <summary>
        /// Activa el menú contextual clásico de Windows 10 en Windows 11 (WinUtil classiccontext) o restaura el nuevo.
        /// </summary>
        public async Task<bool> SetClassicContextMenuEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string clsidPath = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32";
                    const string parentClsid = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
                    using (var hkcu = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default))
                    {
                        if (enable)
                        {
                            using (var key = hkcu.CreateSubKey(clsidPath))
                            {
                                key?.SetValue("", "");
                            }
                            TraceLogger.Log("M3", "Menú contextual clásico de Windows 10 habilitado", "n/a", true);
                        }
                        else
                        {
                            hkcu.DeleteSubKeyTree(parentClsid, false);
                            TraceLogger.Log("M3", "Menú contextual moderno de Windows 11 restaurado", "n/a", true);
                        }
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M3", "SetClassicContextMenuEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        private static void ReadWindowsBuildVersion(SvcHostStatus status)
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(WinVerKeyPath))
                {
                    if (key == null) return;
                    status.WindowsDisplayVersion = key.GetValue("DisplayVersion")?.ToString() ?? "Desconocido";
                    string buildStr = key.GetValue("CurrentBuildNumber")?.ToString() ?? "0";
                    status.WindowsBuildNumber = buildStr;
                    int b;
                    status.IsCompatibleBuild = int.TryParse(buildStr, out b) && b >= 22000;
                }
            }
            catch
            {
                status.WindowsDisplayVersion = "Windows 11";
                status.WindowsBuildNumber = "22000";
                status.IsCompatibleBuild = true;
            }
        }

        public static string GetActivePowerSchemeGuid()
        {
            try
            {
                var res = PsUtil.Run("powercfg.exe", "/getactivescheme");
                var m = Regex.Match(res.StdOut, @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}");
                return m.Success ? m.Value : string.Empty;
            }
            catch { return string.Empty; }
        }

        private static string FindUltimatePlanGuid()
        {
            try
            {
                var res = PsUtil.Run("powercfg.exe", "/list");
                if (!res.Success || string.IsNullOrEmpty(res.StdOut)) return null;

                // 1. Verificar si el esquema base ya existe en la lista de Windows
                if (res.StdOut.IndexOf(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return UltimatePerformanceGuid;
                }

                // 2. Verificar si el esquema duplicado previamente registrado por OPTIRIUM sigue existiendo
                if (!string.IsNullOrEmpty(SettingsStore.DuplicatedUltimatePlanGuid))
                {
                    if (res.StdOut.IndexOf(SettingsStore.DuplicatedUltimatePlanGuid, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return SettingsStore.DuplicatedUltimatePlanGuid;
                    }
                }
            }
            catch { }
            return null;
        }

        private static bool CheckIfUltimatePlanActive()
        {
            try
            {
                string active = GetActivePowerSchemeGuid();
                if (string.IsNullOrEmpty(active)) return false;
                if (active.Equals(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase)) return true;
                if (!string.IsNullOrEmpty(SettingsStore.DuplicatedUltimatePlanGuid) &&
                    active.Equals(SettingsStore.DuplicatedUltimatePlanGuid, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                return false;
            }
            catch { return false; }
        }

        private static bool CheckGameDvrDisabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(GameConfigStorePath))
                {
                    if (key?.GetValue("GameDVR_Enabled") is int val && val == 0) return true;
                }
            }
            catch { }
            return false;
        }

        private static bool CheckTransparencyDisabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(PersonalizePath))
                {
                    if (key?.GetValue("EnableTransparency") is int val && val == 0) return true;
                }
            }
            catch { }
            return false;
        }

        private static bool SetRegistryDword(RegistryKey root, string subKey, string valueName, int value)
        {
            try
            {
                using (var key = root.CreateSubKey(subKey, true))
                {
                    if (key == null) return false;
                    key.SetValue(valueName, value, RegistryValueKind.DWord);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool DeleteRegistryValue(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (var key = root.OpenSubKey(subKey, true))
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
    }
}
