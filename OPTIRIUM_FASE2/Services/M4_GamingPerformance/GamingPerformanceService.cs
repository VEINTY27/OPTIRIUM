using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.Services.M4_GamingPerformance
{
    public class DnsBenchmarkResult
    {
        public string Name { get; set; } = string.Empty;
        public string PrimaryIp { get; set; } = string.Empty;
        public string SecondaryIp { get; set; } = string.Empty;
        public int LatencyMs { get; set; } = 9999;
        public bool Success => LatencyMs < 9999;
    }

    public class GamingPerformanceStatus
    {
        public bool IsUltimatePowerPlanActive { get; set; }
        public bool IsHagsEnabled { get; set; }
        public bool IsGameModeEnabled { get; set; }
        public bool IsWindowedOptimizationsEnabled { get; set; }
        public bool IsMpoDisabled { get; set; }
        public bool IsMouseDelayOptimized { get; set; }
        public bool IsMenuShowDelayOptimized { get; set; }
        public bool IsStartupDelayOptimized { get; set; }
        public bool IsDefenderCpuLimited { get; set; }
        public bool IsNetworkThrottlingDisabled { get; set; }
        public bool IsNagleDisabled { get; set; }
        public bool IsSysMainDisabled { get; set; }
        public bool IsHibernationDisabled { get; set; }
        public bool IsVbsDisabled { get; set; }
        public bool IsDevicePowerSavingDisabled { get; set; }
        public bool IsPowerThrottlingDisabled { get; set; }
        public bool IsNtfsLastAccessDisabled { get; set; }
        public bool IsDeveloperDefenderExclusionsEnabled { get; set; }
        public bool IsLowLatencyModeEnabled { get; set; }
        public bool IsSystemDriveSsd { get; set; } = true;
        public string SystemDriveType { get; set; } = "SSD";
        public string CurrentDnsProvider { get; set; } = "Automático (DHCP)";
    }

    /// <summary>
    /// Módulo M4 - Optimización de Rendimiento, CPU, GPU, Red y Videojuegos.
    /// Incorpora las mejores técnicas de Winhance y WinScript para reducir latencia,
    /// eliminar stuttering de GPU (MPO Fix), desbloquear energía y optimizar la red.
    /// </summary>
    public class GamingPerformanceService
    {
        public const string UltimatePerformanceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        public const string BalancedPerformanceGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";

        private const string GraphicsDriversKey = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
        private const string DwmKey = @"SOFTWARE\Microsoft\Windows\Dwm";
        private const string GameConfigStoreKey = @"System\GameConfigStore";
        private const string GameBarKey = @"Software\Microsoft\GameBar";
        private const string DirectXGpuPrefsKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
        private const string MultimediaSystemProfileKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        private const string MultimediaGamesKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games";
        private const string ExplorerSerializeKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize";
        private const string DefenderScanPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows Defender\Scan";
        private const string DeviceGuardKey = @"SYSTEM\CurrentControlSet\Control\DeviceGuard";
        private const string DeviceGuardPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows\DeviceGuard";

        /// <summary>
        /// Obtiene el estado actual de todas las optimizaciones de rendimiento y gaming en vivo.
        /// </summary>
        public async Task<GamingPerformanceStatus> GetStatusAsync()
        {
            return await Task.Run(() =>
            {
                var status = new GamingPerformanceStatus();

                // 1. Plan de Energía Ultimate
                status.IsUltimatePowerPlanActive = CheckIfUltimatePlanActive();

                // 2. HAGS (Hardware Accelerated GPU Scheduling)
                status.IsHagsEnabled = CheckRegistryDword(Registry.LocalMachine, GraphicsDriversKey, "HwSchMode", 2);

                // 3. Game Mode
                status.IsGameModeEnabled = CheckRegistryDword(Registry.CurrentUser, GameBarKey, "AutoGameModeEnabled", 1);

                // 4. Optimizaciones de juegos en ventana (DirectX Flip Model)
                object dxVal = null;
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(DirectXGpuPrefsKey))
                    {
                        if (k != null) dxVal = k.GetValue("DirectXUserGlobalSettings");
                    }
                }
                catch { }
                if (dxVal is string sDx)
                    status.IsWindowedOptimizationsEnabled = sDx.Contains("SwapEffectUpgradeEnable=1");
                else if (dxVal is int iDx)
                    status.IsWindowedOptimizationsEnabled = iDx == 1;
                else
                    status.IsWindowedOptimizationsEnabled = false;

                // 5. MPO Fix (OverlayTestMode = 5 significa MPO desactivado en Windows DWM)
                status.IsMpoDisabled = CheckRegistryDword(Registry.LocalMachine, DwmKey, "OverlayTestMode", 5);

                // 6. Latencia del ratón
                status.IsMouseDelayOptimized = CheckRegistryString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseHoverTime", "10") ||
                                                CheckRegistryString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseHoverTime", "1");

                // 7. Retardo de menús
                status.IsMenuShowDelayOptimized = CheckRegistryString(Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", "0");

                // 8. Retardo de inicio de aplicaciones
                status.IsStartupDelayOptimized = CheckRegistryDword(Registry.CurrentUser, ExplorerSerializeKey, "StartupDelayInMSec", 0);

                // 9. Límite de CPU de Windows Defender
                status.IsDefenderCpuLimited = CheckRegistryDword(Registry.LocalMachine, DefenderScanPolicyKey, "AvgCPULoadFactor", 25) ||
                                              CheckRegistryDword(Registry.LocalMachine, DefenderScanPolicyKey, "AvgCPULoadFactor", 50);

                // 10. Throttling de red
                status.IsNetworkThrottlingDisabled = CheckRegistryDword(Registry.LocalMachine, MultimediaSystemProfileKey, "NetworkThrottlingIndex", unchecked((int)0xffffffff));

                // 11. SysMain
                status.IsSysMainDisabled = IsServiceDisabled("SysMain");

                // 12. Hibernación
                status.IsHibernationDisabled = CheckRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 0);

                // 13. VBS / HVCI
                status.IsVbsDisabled = CheckRegistryDword(Registry.LocalMachine, DeviceGuardKey, "EnableVirtualizationBasedSecurity", 0);

                // 14. Ahorro de energía en dispositivos (USB y PCIe ASPM)
                status.IsDevicePowerSavingDisabled = CheckIfDevicePowerSavingDisabled();

                // 15. CPU Power Throttling
                status.IsPowerThrottlingDisabled = CheckRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1);

                // 16. Tipo de disco del sistema (SSD vs HDD)
                status.IsSystemDriveSsd = SystemInfoService.IsSystemDriveSsd();
                status.SystemDriveType = SystemInfoService.GetSystemDriveType();

                // 17. Registro de último acceso NTFS
                status.IsNtfsLastAccessDisabled = CheckNtfsLastAccessDisabled();

                // 18. Exclusiones de Defender para máquinas virtuales (VirtualBox)
                status.IsDeveloperDefenderExclusionsEnabled = CheckDeveloperDefenderExclusions();

                // 19. Modo Ultra-Baja Latencia de Windows (GlobalTimerResolutionRequests + Win32PrioritySeparation)
                status.IsLowLatencyModeEnabled = CheckRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1) &&
                                                 CheckRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38);

                // 20. DNS actual aproximado
                status.CurrentDnsProvider = DetectCurrentDnsProvider();

                return status;
            });
        }

        #region Plan de Energía Máximo Rendimiento (Ultimate Performance)

        public async Task<bool> SetUltimatePerformancePowerPlanAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (enable)
                    {
                        var res = RunPowerCfg("-duplicatescheme " + UltimatePerformanceGuid);
                        string targetGuid = UltimatePerformanceGuid;

                        if (res.Success && !string.IsNullOrEmpty(res.Output))
                        {
                            var match = System.Text.RegularExpressions.Regex.Match(
                                res.Output,
                                @"[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}");
                            if (match.Success)
                            {
                                targetGuid = match.Value;
                            }
                        }

                        var setRes = RunPowerCfg("-setactive " + targetGuid);
                        bool ok = setRes.Success;
                        TraceLogger.Log("M4", "Plan de Energía Máximo Rendimiento (Ultimate Performance) " + (ok ? "activado" : "intento fallido"), targetGuid, ok);
                        return ok;
                    }
                    else
                    {
                        var res = RunPowerCfg("-setactive " + BalancedPerformanceGuid);
                        bool ok = res.Success;
                        TraceLogger.Log("M4", "Plan de Energía restaurado a Equilibrado (Balanced)", BalancedPerformanceGuid, ok);
                        return ok;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetUltimatePerformancePowerPlan", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        public static bool CheckIfUltimatePlanActive()
        {
            var res = RunPowerCfg("/getactivescheme");
            if (res.Success && !string.IsNullOrEmpty(res.Output))
            {
                return res.Output.IndexOf(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase) >= 0 ||
                       res.Output.IndexOf("Ultimate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       res.Output.IndexOf("Máximo rendimiento", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return false;
        }

        #endregion

        #region Gráficos, GPU y Latencia de Pantalla (HAGS, MPO, Modo Juego)

        /// <summary>
        /// Activa o desactiva la programación de GPU acelerada por hardware (HAGS).
        /// </summary>
        public async Task<bool> SetHagsEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (enable)
                    {
                        ok = SetRegistryDword(Registry.LocalMachine, GraphicsDriversKey, "HwSchMode", 2);
                        TraceLogger.Log("M4", "HAGS (GPU Scheduling) activado (Modo 2)", "n/a", ok, "Requiere reinicio del equipo");
                    }
                    else
                    {
                        // Restauración limpia: borrar la directiva para que el controlador gráfico use su configuración de fábrica
                        ok = DeleteRegistryValue(Registry.LocalMachine, GraphicsDriversKey, "HwSchMode");
                        TraceLogger.Log("M4", "HAGS restaurado a configuración predeterminada del controlador", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetHagsEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Activa o desactiva Game Mode de Windows 11.
        /// </summary>
        public async Task<bool> SetGameModeEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool b1 = SetRegistryDword(Registry.CurrentUser, GameBarKey, "AutoGameModeEnabled", val);
                    bool b2 = SetRegistryDword(Registry.CurrentUser, GameConfigStoreKey, "GameDVR_Enabled", val);
                    bool ok = b1 || b2;
                    TraceLogger.Log("M4", "Modo Juego de Windows " + (enable ? "activado" : "desactivado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetGameModeEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Optimización para juegos en modo ventana (DirectX Flip Model / Windows 11).
        /// En Windows 11 este parámetro se almacena como REG_SZ ("SwapEffectUpgradeEnable=1;").
        /// </summary>
        public async Task<bool> SetWindowedOptimizationsEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string existing = "";
                    using (var k = Registry.CurrentUser.OpenSubKey(DirectXGpuPrefsKey))
                    {
                        if (k != null) existing = k.GetValue("DirectXUserGlobalSettings")?.ToString() ?? "";
                    }

                    string updated;
                    if (enable)
                    {
                        if (existing.Contains("SwapEffectUpgradeEnable=0"))
                            updated = existing.Replace("SwapEffectUpgradeEnable=0", "SwapEffectUpgradeEnable=1");
                        else if (!existing.Contains("SwapEffectUpgradeEnable=1"))
                            updated = existing.TrimEnd(';') + (string.IsNullOrEmpty(existing) ? "" : ";") + "SwapEffectUpgradeEnable=1;";
                        else
                            updated = existing;
                    }
                    else
                    {
                        if (existing.Contains("SwapEffectUpgradeEnable=1"))
                            updated = existing.Replace("SwapEffectUpgradeEnable=1", "SwapEffectUpgradeEnable=0");
                        else
                            updated = existing;
                    }

                    bool ok = SetRegistryString(Registry.CurrentUser, DirectXGpuPrefsKey, "DirectXUserGlobalSettings", updated);
                    TraceLogger.Log("M4", "Optimizaciones para juegos en ventana (DirectX) " + (enable ? "activadas" : "desactivadas"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetWindowedOptimizationsEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva Multiplane Overlay (MPO) para solucionar problemas de parpadeos negros (flickering),
        /// tirones de framerate y stuttering en GPUs NVIDIA y AMD en Windows 11.
        /// </summary>
        public async Task<bool> SetMpoDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (disable)
                    {
                        ok = SetRegistryDword(Registry.LocalMachine, DwmKey, "OverlayTestMode", 5);
                        TraceLogger.Log("M4", "Multiplane Overlay (MPO Fix) desactivado para eliminar stuttering/parpadeos", "OverlayTestMode=5", ok);
                    }
                    else
                    {
                        ok = DeleteRegistryValue(Registry.LocalMachine, DwmKey, "OverlayTestMode");
                        TraceLogger.Log("M4", "Multiplane Overlay (MPO) restaurado a valor predeterminado", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetMpoDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Latencias del Sistema y Ratón (Mouse & System Latency)

        /// <summary>
        /// Reduce el retardo de respuesta del puntero del ratón a 10 ms (o 1 ms) y optimiza precisión.
        /// </summary>
        public async Task<bool> SetMouseDelayOptimizedAsync(bool optimize)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string mouseKey = @"Control Panel\Mouse";
                    bool ok;
                    if (optimize)
                    {
                        bool b1 = SetRegistryString(Registry.CurrentUser, mouseKey, "MouseHoverTime", "10");
                        bool b2 = SetRegistryString(Registry.CurrentUser, mouseKey, "MouseSpeed", "0");
                        bool b3 = SetRegistryString(Registry.CurrentUser, mouseKey, "MouseThreshold1", "0");
                        bool b4 = SetRegistryString(Registry.CurrentUser, mouseKey, "MouseThreshold2", "0");
                        ok = b1 || b2;
                        TraceLogger.Log("M4", "Retardo y aceleración del ratón optimizados (MouseHoverTime=10ms, Raw Input)", "n/a", ok);
                    }
                    else
                    {
                        SetRegistryString(Registry.CurrentUser, mouseKey, "MouseHoverTime", "400");
                        SetRegistryString(Registry.CurrentUser, mouseKey, "MouseSpeed", "1");
                        ok = true;
                        TraceLogger.Log("M4", "Configuración de ratón restaurada a valores estándar", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetMouseDelayOptimized", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Elimina el retardo de apertura de menús desplegables (MenuShowDelay = 0ms).
        /// </summary>
        public async Task<bool> SetMenuShowDelayOptimizedAsync(bool optimize)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string desktopKey = @"Control Panel\Desktop";
                    string val = optimize ? "0" : "400";
                    bool ok = SetRegistryString(Registry.CurrentUser, desktopKey, "MenuShowDelay", val);
                    TraceLogger.Log("M4", "Retardo de menús desplegables (MenuShowDelay) ajustado a " + val + " ms", "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetMenuShowDelayOptimized", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Elimina el retraso forzado de inicio de aplicaciones al encender Windows (StartupDelayInMSec = 0).
        /// </summary>
        public async Task<bool> SetStartupDelayOptimizedAsync(bool optimize)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (optimize)
                    {
                        ok = SetRegistryDword(Registry.CurrentUser, ExplorerSerializeKey, "StartupDelayInMSec", 0);
                        TraceLogger.Log("M4", "Retraso de arranque de aplicaciones (StartupDelayInMSec) fijado en 0 ms", "n/a", ok);
                    }
                    else
                    {
                        ok = DeleteRegistryValue(Registry.CurrentUser, ExplorerSerializeKey, "StartupDelayInMSec");
                        TraceLogger.Log("M4", "Retraso de arranque de aplicaciones restaurado a fábrica", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetStartupDelayOptimized", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Rendimiento de CPU, Red y Windows Defender

        /// <summary>
        /// Limita el uso máximo de CPU de Windows Defender al 25% para evitar congelamientos o picos del 100%.
        /// </summary>
        public async Task<bool> SetDefenderCpuLimitedAsync(bool limit)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (limit)
                    {
                        ok = SetRegistryDword(Registry.LocalMachine, DefenderScanPolicyKey, "AvgCPULoadFactor", 25);
                        TraceLogger.Log("M4", "Límite de CPU de Windows Defender fijado al 25% (evita picos de saturación)", "AvgCPULoadFactor=25", ok);
                    }
                    else
                    {
                        ok = DeleteRegistryValue(Registry.LocalMachine, DefenderScanPolicyKey, "AvgCPULoadFactor");
                        TraceLogger.Log("M4", "Límite de CPU de Windows Defender restaurado al 50% por defecto", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetDefenderCpuLimited", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva el estrangulamiento de paquetes de red y optimiza la prioridad del sistema para juegos.
        /// </summary>
        public async Task<bool> SetNetworkThrottlingDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.LocalMachine, MultimediaSystemProfileKey, "NetworkThrottlingIndex", unchecked((int)0xffffffff));
                        bool b2 = SetRegistryDword(Registry.LocalMachine, MultimediaSystemProfileKey, "SystemResponsiveness", 0);
                        bool b3 = SetRegistryDword(Registry.LocalMachine, MultimediaGamesKey, "GPU Priority", 8);
                        bool b4 = SetRegistryDword(Registry.LocalMachine, MultimediaGamesKey, "Priority", 6);
                        bool b5 = SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "Scheduling Category", "High");
                        ok = b1 || b2;
                        TraceLogger.Log("M4", "Estrangulamiento de red (Network Throttling) desactivado y prioridad de juegos optimizada", "n/a", ok);
                    }
                    else
                    {
                        SetRegistryDword(Registry.LocalMachine, MultimediaSystemProfileKey, "NetworkThrottlingIndex", 10);
                        SetRegistryDword(Registry.LocalMachine, MultimediaSystemProfileKey, "SystemResponsiveness", 20);
                        SetRegistryDword(Registry.LocalMachine, MultimediaGamesKey, "GPU Priority", 8);
                        SetRegistryDword(Registry.LocalMachine, MultimediaGamesKey, "Priority", 2);
                        SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "Scheduling Category", "Medium");
                        ok = true;
                        TraceLogger.Log("M4", "Prioridades multimedia y red restauradas a fábrica", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetNetworkThrottlingDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva el algoritmo de Nagle (TcpAckFrequency = 1, TCPNoDelay = 1) en las interfaces de red activas.
        /// Reduce la latencia y el ping en juegos multijugador online.
        /// </summary>
        public async Task<bool> SetNagleAlgorithmDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string tcpParamsKey = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
                    using (var baseKey = Registry.LocalMachine.OpenSubKey(tcpParamsKey, true))
                    {
                        if (baseKey == null) return false;

                        string[] subKeys = baseKey.GetSubKeyNames();
                        int val = disable ? 1 : 0;
                        int modified = 0;

                        foreach (string sub in subKeys)
                        {
                            using (var ifaceKey = baseKey.OpenSubKey(sub, true))
                            {
                                if (ifaceKey != null)
                                {
                                    // Solo aplicar a interfaces con IP configurada
                                    var ip = ifaceKey.GetValue("IPAddress") ?? ifaceKey.GetValue("DhcpIPAddress");
                                    if (ip != null)
                                    {
                                        if (disable)
                                        {
                                            ifaceKey.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                                            ifaceKey.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                                            ifaceKey.SetValue("TcpDelAckTicks", 0, RegistryValueKind.DWord);
                                        }
                                        else
                                        {
                                            ifaceKey.DeleteValue("TcpAckFrequency", false);
                                            ifaceKey.DeleteValue("TCPNoDelay", false);
                                            ifaceKey.DeleteValue("TcpDelAckTicks", false);
                                        }
                                        modified++;
                                    }
                                }
                            }
                        }

                        TraceLogger.Log("M4", "Algoritmo de Nagle (TCPNoDelay/TcpAckFrequency) " + (disable ? "desactivado en interfaces de red" : "restaurado"), "Interfaces: " + modified, true);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetNagleAlgorithmDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva o restaura el servicio SysMain (Superfetch).
        /// Protege automáticamente discos mecánicos (HDD) para evitar degradación de arranque y carga.
        /// </summary>
        public async Task<bool> SetSysMainDisabledAsync(bool disable, bool force = false)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool isSsd = SystemInfoService.IsSystemDriveSsd();
                    if (disable)
                    {
                        if (!isSsd && !force)
                        {
                            TraceLogger.Log("M4", "SysMain/Prefetch: Protegido y activo porque se detectó disco mecánico (HDD)", "n/a", true);
                            return false;
                        }

                        RunSc("config SysMain start= disabled");
                        RunSc("stop SysMain");
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", 0);
                        TraceLogger.Log("M4", "Servicio SysMain (Superfetch) deshabilitado (optimización recomendada para SSD)", "n/a", true);
                    }
                    else
                    {
                        RunSc("config SysMain start= auto");
                        RunSc("start SysMain");
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", 3);
                        TraceLogger.Log("M4", "Servicio SysMain (Superfetch) y Prefetch restaurados a Automático", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetSysMainDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva la hibernación y el Inicio Rápido de Windows (libera archivo hiberfil.sys y previene fallos de drivers).
        /// </summary>
        public async Task<bool> SetHibernationDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (disable)
                    {
                        RunPowerCfg("-h off");
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0);
                        TraceLogger.Log("M4", "Hibernación e Inicio Rápido desactivados (Espacio en disco hiberfil.sys liberado)", "n/a", true);
                    }
                    else
                    {
                        RunPowerCfg("-h on");
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 1);
                        TraceLogger.Log("M4", "Hibernación e Inicio Rápido restaurados a valores de fábrica", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetHibernationDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva la seguridad basada en virtualización (VBS) e integridad de memoria (HVCI)
        /// para recuperar entre 5% y 15% de FPS en juegos con procesadores modestos.
        /// </summary>
        public async Task<bool> SetVbsDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (disable)
                    {
                        bool b1 = SetRegistryDword(Registry.LocalMachine, DeviceGuardKey, "EnableVirtualizationBasedSecurity", 0);
                        bool b2 = SetRegistryDword(Registry.LocalMachine, DeviceGuardPolicyKey, "EnableVirtualizationBasedSecurity", 0);
                        bool b3 = SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0);
                        ok = b1 || b3;
                        TraceLogger.Log("M4", "VBS e Integridad de Memoria (HVCI) desactivados (máximo FPS para gaming)", "n/a", ok, "Requiere reinicio");
                    }
                    else
                    {
                        // Restauración limpia: borrar las claves de directiva inyectadas para que Windows vuelva al estado de fábrica de firmware
                        DeleteRegistryValue(Registry.LocalMachine, DeviceGuardPolicyKey, "EnableVirtualizationBasedSecurity");
                        DeleteRegistryValue(Registry.LocalMachine, DeviceGuardKey, "EnableVirtualizationBasedSecurity");
                        DeleteRegistryValue(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
                        ok = true;
                        TraceLogger.Log("M4", "VBS e Integridad de Memoria (HVCI) restaurados a configuración original de firmware", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetVbsDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Servidores DNS de Alta Velocidad y Privacidad

        public async Task<bool> SetDnsProviderAsync(string provider)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string primary = "", secondary = "";
                    switch (provider?.ToLowerInvariant())
                    {
                        case "cloudflare":
                            primary = "1.1.1.1";
                            secondary = "1.0.0.1";
                            break;
                        case "google":
                            primary = "8.8.8.8";
                            secondary = "8.8.4.4";
                            break;
                        case "quad9":
                            primary = "9.9.9.9";
                            secondary = "149.112.112.112";
                            break;
                        case "adguard":
                            primary = "94.140.14.14";
                            secondary = "94.140.15.15";
                            break;
                        default:
                            // DHCP
                            break;
                    }

                    // Obtener nombre del adaptador activo con puerta de enlace
                    string activeInterface = GetActiveNetworkInterfaceName();
                    if (string.IsNullOrEmpty(activeInterface))
                    {
                        TraceLogger.Log("M4", "Cambio de DNS", "n/a", false, "No se encontró un adaptador de red activo.");
                        return false;
                    }

                    if (string.IsNullOrEmpty(primary))
                    {
                        // DHCP
                        RunNetsh(string.Format("interface ip set dns name=\"{0}\" source=dhcp", activeInterface));
                        TraceLogger.Log("M4", "DNS configurado a DHCP automático en " + activeInterface, "DHCP", true);
                    }
                    else
                    {
                        RunNetsh(string.Format("interface ip set dns name=\"{0}\" static {1} primary", activeInterface, primary));
                        if (!string.IsNullOrEmpty(secondary))
                        {
                            RunNetsh(string.Format("interface ip add dns name=\"{0}\" {1} index=2", activeInterface, secondary));
                        }
                        TraceLogger.Log("M4", "DNS cambiado a " + provider + " (" + primary + ", " + secondary + ") en " + activeInterface, provider, true);
                    }

                    // Flush DNS
                    RunProcess("ipconfig.exe", "/flushdns");
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetDnsProvider", provider, false, ex.Message);
                    return false;
                }
            });
        }

        private static string GetActiveNetworkInterfaceName()
        {
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus == OperationalStatus.Up &&
                        (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet || nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211))
                    {
                        var ipProps = nic.GetIPProperties();
                        if (ipProps.GatewayAddresses.Count > 0)
                        {
                            return nic.Name;
                        }
                    }
                }
            }
            catch { }
            return string.Empty;
        }

        private static string DetectCurrentDnsProvider()
        {
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus == OperationalStatus.Up)
                    {
                        var ipProps = nic.GetIPProperties();
                        foreach (var dns in ipProps.DnsAddresses)
                        {
                            string s = dns.ToString();
                            if (s == "1.1.1.1" || s == "1.0.0.1") return "Cloudflare (1.1.1.1)";
                            if (s == "8.8.8.8" || s == "8.8.4.4") return "Google (8.8.8.8)";
                            if (s == "9.9.9.9") return "Quad9 (9.9.9.9)";
                            if (s == "94.140.14.14") return "AdGuard (94.140.14.14)";
                        }
                    }
                }
            }
            catch { }
            return "Automático (DHCP)";
        }

        /// <summary>
        /// Mide la latencia de ida y vuelta (RTT en ms) vía TCP en el puerto 53 hacia los principales servidores DNS neutros y de alta velocidad.
        /// Inspirado en el benchmark de latencia de APBOptimizer (WinUtil).
        /// </summary>
        public async Task<List<DnsBenchmarkResult>> BenchmarkDnsProvidersAsync(int timeoutMs = 1500)
        {
            var providers = new List<(string Name, string Primary, string Secondary)>
            {
                ("Cloudflare", "1.1.1.1", "1.0.0.1"),
                ("Google", "8.8.8.8", "8.8.4.4"),
                ("Quad9", "9.9.9.9", "149.112.112.112"),
                ("AdGuard", "94.140.14.14", "94.140.15.15"),
                ("OpenDNS", "208.67.222.222", "208.67.220.220")
            };

            var tasks = providers.Select(async p =>
            {
                int latency = 9999;
                try
                {
                    using (var client = new TcpClient())
                    {
                        var sw = Stopwatch.StartNew();
                        var connectTask = client.ConnectAsync(p.Primary, 53);
                        var delayTask = Task.Delay(timeoutMs);
                        var completed = await Task.WhenAny(connectTask, delayTask);
                        sw.Stop();
                        if (completed == connectTask && client.Connected)
                        {
                            latency = (int)sw.ElapsedMilliseconds;
                        }
                    }
                }
                catch { }
                return new DnsBenchmarkResult
                {
                    Name = p.Name,
                    PrimaryIp = p.Primary,
                    SecondaryIp = p.Secondary,
                    LatencyMs = latency
                };
            });

            var results = (await Task.WhenAll(tasks)).OrderBy(r => r.LatencyMs).ToList();
            TraceLogger.Log("M4", "Benchmark de latencia DNS completado", "n/a", true,
                string.Join(", ", results.Select(r => string.Format("{0}: {1}ms", r.Name, r.LatencyMs))));
            return results;
        }

        #endregion

        #region Latencia de Periféricos y Throttling de CPU

        private static bool CheckIfDevicePowerSavingDisabled()
        {
            try
            {
                var res = RunPowerCfg("/query SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226");
                if (res.Success && res.Output.Contains("0x00000000"))
                {
                    return true;
                }
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Desactiva la suspensión selectiva USB y la administración de energía de enlaces PCIe (ASPM) en el plan activo.
        /// Erradica micro-cortes, desconexiones y latencia en ratones, teclados, tarjetas de audio USB y unidades NVMe/GPU.
        /// </summary>
        public async Task<bool> SetDevicePowerSavingDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string usbSub = "2a737441-1930-4402-8d77-b2bebba308a3";
                    const string usbSetting = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";
                    const string pcieSub = "501a4d13-42af-4429-9fd1-a8218c268e20";
                    const string pcieSetting = "ee12f906-d277-404b-b6da-e5fa1a576df5";

                    if (disable)
                    {
                        if (SettingsStore.OriginalUsbSuspend == -1)
                        {
                            var q = RunPowerCfg(string.Format("/query SCHEME_CURRENT {0} {1}", usbSub, usbSetting));
                            SettingsStore.OriginalUsbSuspend = (q.Success && q.Output.Contains("0x00000000")) ? 0 : 1;
                            SettingsStore.Save();
                        }
                        if (SettingsStore.OriginalPcieLinkState == -1)
                        {
                            var q = RunPowerCfg(string.Format("/query SCHEME_CURRENT {0} {1}", pcieSub, pcieSetting));
                            SettingsStore.OriginalPcieLinkState = (q.Success && q.Output.Contains("0x00000000")) ? 0 : 1;
                            SettingsStore.Save();
                        }

                        // 0 = Desactivado (Máximo rendimiento, sin suspensión)
                        RunPowerCfg(string.Format("/setacvalueindex SCHEME_CURRENT {0} {1} 0", usbSub, usbSetting));
                        RunPowerCfg(string.Format("/setacvalueindex SCHEME_CURRENT {0} {1} 0", pcieSub, pcieSetting));
                        RunPowerCfg("/setactive SCHEME_CURRENT");
                        TraceLogger.Log("M4", "Suspensión de dispositivos (USB y PCIe ASPM) desactivada para cero latencia", "n/a", true);
                    }
                    else
                    {
                        int usbVal = SettingsStore.OriginalUsbSuspend >= 0 ? SettingsStore.OriginalUsbSuspend : 1;
                        int pcieVal = SettingsStore.OriginalPcieLinkState >= 0 ? SettingsStore.OriginalPcieLinkState : 1;

                        RunPowerCfg(string.Format("/setacvalueindex SCHEME_CURRENT {0} {1} {2}", usbSub, usbSetting, usbVal));
                        RunPowerCfg(string.Format("/setacvalueindex SCHEME_CURRENT {0} {1} {2}", pcieSub, pcieSetting, pcieVal));
                        RunPowerCfg("/setactive SCHEME_CURRENT");
                        TraceLogger.Log("M4", "Suspensión de dispositivos (USB/PCIe) restaurada a configuración original", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetDevicePowerSavingDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva el Power Throttling de la CPU para evitar que Windows baje la frecuencia de hilos en segundo plano asignados a juegos o emuladores.
        /// </summary>
        public async Task<bool> SetPowerThrottlingDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string powerThrottlingKey = @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling";
                    if (disable)
                    {
                        if (SettingsStore.OriginalPowerThrottling == -1)
                        {
                            bool hasKey = CheckRegistryDword(Registry.LocalMachine, powerThrottlingKey, "PowerThrottlingOff", 1);
                            SettingsStore.OriginalPowerThrottling = hasKey ? 1 : 0;
                            SettingsStore.Save();
                        }

                        bool ok = SetRegistryDword(Registry.LocalMachine, powerThrottlingKey, "PowerThrottlingOff", 1);
                        TraceLogger.Log("M4", "CPU Power Throttling desactivado", "n/a", ok, "Prioridad de frecuencia completa en tareas y juegos");
                        return ok;
                    }
                    else
                    {
                        if (SettingsStore.OriginalPowerThrottling == 1)
                        {
                            SetRegistryDword(Registry.LocalMachine, powerThrottlingKey, "PowerThrottlingOff", 1);
                        }
                        else
                        {
                            DeleteRegistryValue(Registry.LocalMachine, powerThrottlingKey, "PowerThrottlingOff");
                        }
                        TraceLogger.Log("M4", "CPU Power Throttling restaurado a fábrica", "n/a", true);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetPowerThrottlingDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Helpers de Registro y Comandos

        internal static bool SetRegistryDword(RegistryKey root, string keyPath, string valueName, int value)
        {
            try
            {
                using (var k = root.CreateSubKey(keyPath, RegistryKeyPermissionCheck.ReadWriteSubTree))
                {
                    if (k != null)
                    {
                        k.SetValue(valueName, value, RegistryValueKind.DWord);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        internal static bool SetRegistryString(RegistryKey root, string keyPath, string valueName, string value)
        {
            try
            {
                using (var k = root.CreateSubKey(keyPath, RegistryKeyPermissionCheck.ReadWriteSubTree))
                {
                    if (k != null)
                    {
                        k.SetValue(valueName, value, RegistryValueKind.String);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        internal static bool DeleteRegistryValue(RegistryKey root, string keyPath, string valueName)
        {
            try
            {
                using (var k = root.OpenSubKey(keyPath, true))
                {
                    if (k != null)
                    {
                        k.DeleteValue(valueName, false);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool CheckRegistryDword(RegistryKey root, string keyPath, string valueName, int expected)
        {
            try
            {
                using (var k = root.OpenSubKey(keyPath, false))
                {
                    if (k != null)
                    {
                        object val = k.GetValue(valueName);
                        if (val is int iVal) return iVal == expected;
                        if (val != null && int.TryParse(val.ToString(), out int parsed)) return parsed == expected;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool CheckRegistryString(RegistryKey root, string keyPath, string valueName, string expected)
        {
            try
            {
                using (var k = root.OpenSubKey(keyPath, false))
                {
                    if (k != null)
                    {
                        object val = k.GetValue(valueName);
                        return string.Equals(val?.ToString(), expected, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch { }
            return false;
        }

        #region Optimizaciones de Disco NTFS y Entorno de Desarrollo

        private bool CheckNtfsLastAccessDisabled()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\FileSystem"))
                {
                    if (k != null)
                    {
                        var val = k.GetValue("NtfsDisableLastAccessUpdate");
                        if (val is int i) return (i & 1) == 1 || i == 1;
                        if (val is long l) return (l & 1) == 1 || l == 1;
                        if (val != null && int.TryParse(val.ToString(), out int p)) return (p & 1) == 1 || p == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Desactiva o restaura la marca de tiempo de último acceso en NTFS (reduce miles de escrituras en disco en HDDs y compiladores).
        /// </summary>
        public async Task<bool> SetNtfsLastAccessDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (SettingsStore.OriginalNtfsLastAccess < 0)
                    {
                        SettingsStore.OriginalNtfsLastAccess = CheckNtfsLastAccessDisabled() ? 1 : 2;
                        SettingsStore.Save();
                    }

                    if (disable)
                    {
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", 1);
                        RunProcess("fsutil.exe", "behavior set disablelastaccess 1");
                        TraceLogger.Log("M4", "Registro de último acceso NTFS deshabilitado (ahorro masivo de E/S en disco)", "n/a", true);
                    }
                    else
                    {
                        int orig = SettingsStore.OriginalNtfsLastAccess >= 0 ? SettingsStore.OriginalNtfsLastAccess : 2;
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", orig);
                        RunProcess("fsutil.exe", "behavior set disablelastaccess " + orig);
                        TraceLogger.Log("M4", "Registro de último acceso NTFS restaurado al valor predeterminado", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetNtfsLastAccessDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        private bool CheckDeveloperDefenderExclusions()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender\Exclusions\Processes"))
                {
                    if (k != null)
                    {
                        return k.GetValue("VirtualBoxVM.exe") != null;
                    }
                }
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Añade o remueve exclusiones de Microsoft Defender para máquinas virtuales (VirtualBox y discos .vdi, .vmdk).
        /// </summary>
        public async Task<bool> SetDeveloperDefenderExclusionsAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (enable)
                    {
                        // Comprobar si ya existía previamente antes de que OPTIRIUM la aplique
                        bool alreadyExisted = false;
                        try
                        {
                            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender\Exclusions\Processes"))
                            {
                                if (k != null && k.GetValue("VirtualBoxVM.exe") != null)
                                {
                                    alreadyExisted = true;
                                }
                            }
                        }
                        catch { }

                        // Si ya existía, guardamos 2 para protegerla y nunca borrarla en reversión
                        SettingsStore.OriginalDeveloperDefenderExclusions = alreadyExisted ? 2 : 1;
                        SettingsStore.Save();

                        string script = "Add-MpPreference -ExclusionProcess @('VirtualBoxVM.exe') -ExclusionExtension @('.vdi','.vmdk') -ErrorAction SilentlyContinue";
                        OPTIRIUM_FASE2.Services.M0_SafeGuard.PsUtil.RunPs(script, 15000);
                        TraceLogger.Log("M4", "Exclusiones de Defender aplicadas (solo discos de máquinas virtuales)", "n/a", true);
                    }
                    else
                    {
                        // Solo revertir si fueron aplicadas exclusivamente por OPTIRIUM (1) y no eran preexistentes (2)
                        if (SettingsStore.OriginalDeveloperDefenderExclusions == 1)
                        {
                            string script = "Remove-MpPreference -ExclusionProcess @('VirtualBoxVM.exe') -ExclusionExtension @('.vdi','.vmdk') -ErrorAction SilentlyContinue";
                            OPTIRIUM_FASE2.Services.M0_SafeGuard.PsUtil.RunPs(script, 15000);
                            SettingsStore.OriginalDeveloperDefenderExclusions = 0;
                            SettingsStore.Save();
                            TraceLogger.Log("M4", "Exclusiones de Defender para máquinas virtuales removidas", "n/a", true);
                        }
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetDeveloperDefenderExclusions", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Activa o restaura el modo de Ultra-Baja Latencia de Windows (GlobalTimerResolutionRequests a 1ms y Win32PrioritySeparation 0x26).
        /// Elimina micro-retrasos de entrada de teclado/ratón y reduce el stuttering de audio y juegos en Windows 11.
        /// </summary>
        public async Task<bool> SetLowLatencyModeEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (SettingsStore.OriginalGlobalTimer < 0)
                    {
                        int rawTimer = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests");
                        SettingsStore.OriginalGlobalTimer = (rawTimer >= 0) ? rawTimer : 0;
                        int rawPri = ReadRegistryDwordOrMinusOne(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation");
                        SettingsStore.OriginalPrioritySeparation = (rawPri >= 0) ? rawPri : 2;
                        SettingsStore.Save();
                    }

                    if (enable)
                    {
                        // 1. Temporizador kernel global de alta precisión (1ms constante para eliminar input lag y stuttering)
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1);

                        // 2. Prioridad máxima para aplicaciones en primer plano (Win32PrioritySeparation 0x26 = 38)
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38);

                        // 3. Sensibilidad a baja latencia en el planificador multimedia
                        SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "Latency Sensitive", "True");
                        SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "Background Only", "False");
                        SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "SFIO Priority", "High");
                        SetRegistryDword(Registry.LocalMachine, MultimediaGamesKey, "Clock Rate", 10000);

                        TraceLogger.Log("M4", "Modo Ultra-Baja Latencia de Windows activado (Global Timer + CPU Quantum)", "n/a", true);
                    }
                    else
                    {
                        int origTimer = SettingsStore.OriginalGlobalTimer >= 0 ? SettingsStore.OriginalGlobalTimer : 0;
                        if (origTimer == 0)
                            DeleteRegistryValue(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests");
                        else
                            SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", origTimer);

                        int origPri = SettingsStore.OriginalPrioritySeparation >= 0 ? SettingsStore.OriginalPrioritySeparation : 2;
                        SetRegistryDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", origPri);

                        SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "Latency Sensitive", "False");
                        SetRegistryString(Registry.LocalMachine, MultimediaGamesKey, "SFIO Priority", "Normal");

                        TraceLogger.Log("M4", "Modo Baja Latencia restaurado a configuración predeterminada", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M4", "SetLowLatencyModeEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        private static int ReadRegistryDwordOrMinusOne(RegistryKey root, string keyPath, string valueName)
        {
            try
            {
                using (var k = root.OpenSubKey(keyPath, false))
                {
                    if (k != null)
                    {
                        object val = k.GetValue(valueName);
                        if (val is int iVal) return iVal;
                        if (val != null && int.TryParse(val.ToString(), out int parsed)) return parsed;
                    }
                }
            }
            catch { }
            return -1;
        }

        private static bool IsServiceDisabled(string serviceName)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName, false))
                {
                    if (k != null)
                    {
                        object val = k.GetValue("Start");
                        if (val is int startVal) return startVal == 4; // 4 = Disabled
                    }
                }
            }
            catch { }
            return false;
        }

        internal static (bool Success, string Output) RunPowerCfg(string args)
        {
            return RunProcess("powercfg.exe", args);
        }

        internal static (bool Success, string Output) RunSc(string args)
        {
            return RunProcess("sc.exe", args);
        }

        private static (bool Success, string Output) RunNetsh(string args)
        {
            return RunProcess("netsh.exe", args);
        }

        private static (bool Success, string Output) RunProcess(string fileName, string args)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        string outStr = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(5000);
                        return (p.ExitCode == 0, outStr);
                    }
                }
            }
            catch { }
            return (false, string.Empty);
        }

        #endregion
    }
}
