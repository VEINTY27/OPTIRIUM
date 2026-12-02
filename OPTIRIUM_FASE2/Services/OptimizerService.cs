using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;
using OPTIRIUM_FASE2.Services.M1_IAPurge;
using OPTIRIUM_FASE2.Services.M2_Debloater;
using OPTIRIUM_FASE2.Services.M3_SmartSvcHost;
using OPTIRIUM_FASE2.Services.M4_GamingPerformance;
using OPTIRIUM_FASE2.Services.M5_SystemCustomization;

namespace OPTIRIUM_FASE2.Services
{
    public class NativeProfileResult
    {
        public bool Success { get; set; } = true;
        public string ProfileKey { get; set; } = string.Empty;
        public string ProfileTitle { get; set; } = string.Empty;
        public List<string> AppliedDetails { get; } = new List<string>();
        public List<string> FailedDetails { get; } = new List<string>();
    }

    /// <summary>
    /// Contrato de las acciones de optimización del sistema.
    /// </summary>
    public interface IOptimizerService
    {
        SafeGuardService SafeGuard { get; }
        IAPurgeService IAPurge { get; }
        DebloaterService Debloater { get; }
        SmartSvcHostService SmartSvcHost { get; }
        GamingPerformanceService Gaming { get; }
        SystemCustomizationService Customization { get; }

        Task<RestorePoint> CreateRestorePointAsync(IProgress<int> progress);
        Task RestoreAsync(RestorePoint point, IProgress<int> progress);
        Task<bool> ApplyPausesAsync(IEnumerable<PauseItem> items, IProgress<int> progress);
        Task<CleanResult> CleanAsync(IEnumerable<CleanItem> items, IProgress<int> progress);
        Task<bool> ApplyMemoryGroupingAsync(IProgress<int> progress);
        Task<bool> RevertAllAsync(IProgress<int> progress);
        Task<NativeProfileResult> ApplyNativeProfileAsync(string profileKey, IProgress<int> progress);
    }

    /// <summary>
    /// Implementación REAL de producción con llamadas directas al Registro, PowerShell VSS,
    /// paquetes AppX/Winget y API Win32 de Windows 11.
    /// </summary>
    public class WindowsOptimizerService : IOptimizerService
    {
        private readonly SafeGuardService _safeGuard = new SafeGuardService();
        private readonly IAPurgeService _iaPurge = new IAPurgeService();
        private readonly DebloaterService _debloater = new DebloaterService();
        private readonly SmartSvcHostService _svcHost = new SmartSvcHostService();
        private readonly GamingPerformanceService _gaming = new GamingPerformanceService();
        private readonly SystemCustomizationService _customization = new SystemCustomizationService();

        public SafeGuardService SafeGuard => _safeGuard;
        public IAPurgeService IAPurge => _iaPurge;
        public DebloaterService Debloater => _debloater;
        public SmartSvcHostService SmartSvcHost => _svcHost;
        public GamingPerformanceService Gaming => _gaming;
        public SystemCustomizationService Customization => _customization;

        public async Task<RestorePoint> CreateRestorePointAsync(IProgress<int> progress)
        {
            var res = await _safeGuard.CreateRestorePointAsync("OPTIRIUM_SafeGuard_Punto_Restauracion", progress);
            if (!res.Success)
            {
                throw new InvalidOperationException(res.Message);
            }
            return new RestorePoint
            {
                Name = "Punto de Restauración OPTIRIUM",
                Note = "Escudo SafeGuard Verificado",
                Created = DateTime.Now,
                IsNew = true
            };
        }

        public async Task RestoreAsync(RestorePoint point, IProgress<int> progress)
        {
            progress?.Report(30);
            await Task.Run(() =>
            {
                try
                {
                    // Abre el Asistente Oficial de Restauración de Windows (rstrui.exe)
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "rstrui.exe",
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M0", "Iniciar rstrui.exe", "n/a", false, ex.Message);
                }
            });
            progress?.Report(100);
        }

        public async Task<bool> ApplyPausesAsync(IEnumerable<PauseItem> items, IProgress<int> progress)
        {
            progress?.Report(10);
            SmartSvcHostService.EnsureOriginalBaselineRecorded();
            var itemList = items.ToList();
            int successCount = 0;
            int totalAttempted = 0;

            foreach (var item in itemList)
            {
                string id = (item.Id ?? "").ToLowerInvariant();
                bool itemOk = false;
                totalAttempted++;

                switch (id)
                {
                    case "copilot":
                        itemOk = await _iaPurge.SetCopilotDisabledAsync(item.IsPaused);
                        break;
                    case "recall":
                        itemOk = await _iaPurge.SetRecallDisabledAsync(item.IsPaused);
                        break;
                    case "widgets":
                        itemOk = await _iaPurge.SetWidgetsDisabledAsync(item.IsPaused);
                        break;
                    case "telemetry":
                        itemOk = await _iaPurge.SetTelemetryDisabledAsync(item.IsPaused);
                        break;
                    case "deliveryopt":
                        itemOk = await _iaPurge.SetDeliveryOptimizationDisabledAsync(item.IsPaused);
                        break;
                    case "bgservices":
                        itemOk = await _iaPurge.SetBackgroundServicesOptimizedAsync(item.IsPaused);
                        break;
                    case "bingsearch":
                        itemOk = await _iaPurge.SetBingSearchTelemetryDisabledAsync(item.IsPaused);
                        break;
                    case "targetads":
                        bool a1 = await _iaPurge.SetTargetAdsDisabledAsync(item.IsPaused);
                        bool a2 = await _iaPurge.SetActivityHistoryDisabledAsync(item.IsPaused);
                        bool a3 = await _iaPurge.SetFeedbackNagDisabledAsync(item.IsPaused);
                        itemOk = a1 || a2 || a3;
                        break;
                    case "edge":
                        itemOk = await _iaPurge.SetEdgeBackgroundModeDisabledAsync(item.IsPaused);
                        break;
                    case "notepadai":
                        itemOk = await _iaPurge.SetNotepadAiDisabledAsync(item.IsPaused);
                        break;
                    case "paintai":
                        itemOk = await _iaPurge.SetPaintAiDisabledAsync(item.IsPaused);
                        break;
                    case "officeai":
                        itemOk = await _iaPurge.SetOfficeAiDisabledAsync(item.IsPaused);
                        break;
                    case "clicktodo":
                        itemOk = await _iaPurge.SetClickToDoAndAgentConnectorsDisabledAsync(item.IsPaused);
                        break;
                    case "thirdpartytelem":
                        itemOk = await _iaPurge.SetThirdPartyTelemetryDisabledAsync(item.IsPaused);
                        break;
                    case "bitlocker":
                        itemOk = await _iaPurge.SetBitLockerAutoEncryptionPreventedAsync(item.IsPaused);
                        break;
                    case "wpbt":
                        itemOk = await _iaPurge.SetWpbtExecutionDisabledAsync(item.IsPaused);
                        break;
                    case "wifisense":
                        itemOk = await _iaPurge.SetWiFiSenseDisabledAsync(item.IsPaused);
                        break;
                    case "apppermissions":
                        itemOk = await _iaPurge.SetAppPermissionsRestrictedAsync(item.IsPaused);
                        break;
                    case "xbox":
                        itemOk = await _iaPurge.SetXboxServicesOptimizedAsync(item.IsPaused);
                        break;
                    case "ucpd":
                        itemOk = await _iaPurge.SetUcpdDisabledAsync(item.IsPaused);
                        break;
                    case "securityupdates":
                        itemOk = await _iaPurge.SetSecurityUpdatesOnlyAsync(item.IsPaused);
                        break;
                    default:
                        itemOk = false;
                        TraceLogger.Log("M1", "Interruptor desconocido ignorado: " + id, "n/a", false);
                        break;
                }

                if (itemOk) successCount++;
            }

            progress?.Report(100);
            return totalAttempted == 0 || successCount > 0;
        }

        public async Task<CleanResult> CleanAsync(IEnumerable<CleanItem> items, IProgress<int> progress)
        {
            var res = new CleanResult();
            progress?.Report(10);
            var itemsList = items.ToList();

            // 1. Limpieza de temporales y caché (%TEMP%, Windows\Temp, DNS)
            var tempItem = itemsList.FirstOrDefault(i => i.Id == "TempFiles" || (i.Title ?? "").ToLowerInvariant().Contains("temporal"));
            if (tempItem != null && tempItem.IsSelected)
            {
                long bytes = await _debloater.CleanTemporaryFilesAsync();
                res.TempBytesCleaned += bytes;
                res.CleanedIds.Add(tempItem.Id);
            }

            // 1.1 Limpieza explícita y estrictamente opcional de la carpeta Descargas de usuario
            var downloadsItem = itemsList.FirstOrDefault(i => i.Id == "UserDownloads");
            if (downloadsItem != null && downloadsItem.IsSelected)
            {
                long bytes = await _debloater.CleanUserDownloadsAsync();
                res.TempBytesCleaned += bytes;
                res.CleanedIds.Add(downloadsItem.Id);
            }

            // 1.2 Limpieza de caché de navegadores web (Chrome, Edge, Firefox, Brave)
            var browserItem = itemsList.FirstOrDefault(i => i.Id == "BrowserCache");
            if (browserItem != null && browserItem.IsSelected)
            {
                long bytes = await _debloater.CleanBrowserCacheAsync();
                res.TempBytesCleaned += bytes;
                res.CleanedIds.Add(browserItem.Id);
            }

            // 1.3 Vaciar Papelera de Reciclaje
            var recycleItem = itemsList.FirstOrDefault(i => i.Id == "RecycleBin");
            if (recycleItem != null && recycleItem.IsSelected)
            {
                bool binOk = await _debloater.EmptyRecycleBinAsync();
                if (binOk)
                {
                    res.CleanedIds.Add(recycleItem.Id);
                }
            }

            progress?.Report(40);

            // 2. Desinstalación de paquetes bloatware seleccionados usando ID
            var catalog = await _debloater.GetCatalogAsync();
            var toRemove = new List<BloatwareAppItem>();

            foreach (var cleanItem in itemsList)
            {
                if (!cleanItem.IsSelected) continue;
                if (cleanItem.Id == "TempFiles" || cleanItem.Id == "UserDownloads" || cleanItem.Id == "RecycleBin" || cleanItem.Id == "BrowserCache") continue;

                var match = catalog.FirstOrDefault(c => c.Id.Equals(cleanItem.Id, StringComparison.OrdinalIgnoreCase));
                if (match != null && match.IsInstalled)
                {
                    toRemove.Add(match);
                }
            }

            progress?.Report(60);

            if (toRemove.Count > 0)
            {
                var removed = await _debloater.RemoveSelectedPackagesAsync(toRemove, (desc, pct) =>
                {
                    int scaled = 60 + (int)(pct * 0.35);
                    progress?.Report(scaled);
                });
                res.PackagesRemoved = removed.Count;
                res.CleanedIds.AddRange(removed);
            }

            // 3. Bloqueo de reinstalación automática de bloatware solo si se eliminaron paquetes
            if (res.PackagesRemoved > 0)
            {
                await _debloater.DisableConsumerFeaturesAsync(true);
            }

            // Optimización TRIM solo si se limpiaron temporales
            if (res.TempBytesCleaned > 0)
            {
                await _debloater.OptimizeTrimAsync();
            }

            progress?.Report(100);
            return res;
        }

        public async Task<bool> ApplyMemoryGroupingAsync(IProgress<int> progress)
        {
            progress?.Report(20);
            var status = await _svcHost.GetStatusAsync();
            progress?.Report(50);

            // Umbral adaptativo según RAM física instalada
            uint target = status.RecommendedThresholdKB;
            bool ok = await _svcHost.ApplyOptimizedThresholdAsync(target);
            progress?.Report(75);

            // Ajustes complementarios de rendimiento
            bool powerOk = await _svcHost.SetUltimatePerformancePowerPlanAsync(true);
            bool dvrOk = await _svcHost.SetGameDvrDisabledAsync(true);
            bool transOk = await _svcHost.SetTransparencyDisabledAsync(true);

            progress?.Report(100);
            return ok && dvrOk && transOk;
        }

        public async Task<bool> RevertAllAsync(IProgress<int> progress)
        {
            progress?.Report(10);

            // 1. Restaurar umbral SvcHost a fábrica o valor previo de línea base
            bool svcOk = await _svcHost.RestoreDefaultThresholdAsync();
            bool powerOk = await _svcHost.SetUltimatePerformancePowerPlanAsync(false);
            bool dvrOk = await _svcHost.SetGameDvrDisabledAsync(false);
            bool transOk = await _svcHost.SetTransparencyDisabledAsync(false);
            bool contextMenuOk = await _svcHost.SetClassicContextMenuEnabledAsync(false);
            bool endTaskOk = await _svcHost.SetTaskbarEndTaskEnabledAsync(false);
            bool fileExtOk = await _svcHost.SetShowFileExtensionsAsync(false);
            bool menuDelayOk = await _svcHost.SetMenuDelayOptimizedAsync(false);

            progress?.Report(35);

            // 2. Restaurar ajustes de Gaming, Rendimiento y VBS con base en la línea base guardada
            if (SettingsStore.OriginalMpo == -1)
                await _gaming.SetMpoDisabledAsync(false);
            else
                GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", SettingsStore.OriginalMpo);

            await _gaming.SetMouseDelayOptimizedAsync(false);
            await _gaming.SetNetworkThrottlingDisabledAsync(false);
            await _gaming.SetNagleAlgorithmDisabledAsync(false);
            await _gaming.SetDefenderCpuLimitedAsync(false);
            await _gaming.SetDevicePowerSavingDisabledAsync(false);
            await _gaming.SetPowerThrottlingDisabledAsync(false);

            // VBS / HVCI
            if (SettingsStore.OriginalVbs == -1)
            {
                await _gaming.SetVbsDisabledAsync(false);
            }
            else if (SettingsStore.OriginalVbs == 1)
            {
                GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 1);
            }
            else if (SettingsStore.OriginalVbs == 0)
            {
                GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0);
            }

            if (SettingsStore.OriginalHvci == -1)
            {
                GamingPerformanceService.DeleteRegistryValue(Microsoft.Win32.Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled");
            }
            else if (SettingsStore.OriginalHvci >= 0)
            {
                GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", SettingsStore.OriginalHvci);
            }

            // HAGS (Hardware-Accelerated GPU Scheduling)
            if (SettingsStore.OriginalHagsMode == -1)
                await _gaming.SetHagsEnabledAsync(false);
            else
                GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", SettingsStore.OriginalHagsMode);

            // Game Mode (-1 = no hay linea base: no se toca nada, para no forzar un estado que el usuario no tenia)
            if (SettingsStore.OriginalGameMode == 0)
                await _gaming.SetGameModeEnabledAsync(false);
            else if (SettingsStore.OriginalGameMode == 1)
                await _gaming.SetGameModeEnabledAsync(true);

            // Hibernación e Inicio Rápido (-1 = sin linea base: no se toca)
            if (SettingsStore.OriginalHibernate == 0)
                await _gaming.SetHibernationDisabledAsync(true);
            else if (SettingsStore.OriginalHibernate == 1)
                await _gaming.SetHibernationDisabledAsync(false);

            // Prefetch y SysMain
            if (SettingsStore.OriginalSysMain == 2)
            {
                GamingPerformanceService.RunSc("config SysMain start= auto");
                GamingPerformanceService.RunSc("start SysMain");
            }
            else if (SettingsStore.OriginalSysMain == 3)
            {
                // Start=3 es "manual" (demand), no "automatico"
                GamingPerformanceService.RunSc("config SysMain start= demand");
            }
            else if (SettingsStore.OriginalSysMain == 4)
            {
                GamingPerformanceService.RunSc("stop SysMain");
                GamingPerformanceService.RunSc("config SysMain start= disabled");
            }
            else if (SettingsStore.OriginalSysMain == -1)
            {
                // Sin linea base: solo si SysMain esta desactivado ahora, se devuelve al valor por defecto de Windows (automatico)
                var sysStatus = await _gaming.GetStatusAsync();
                if (sysStatus.IsSysMainDisabled) await _gaming.SetSysMainDisabledAsync(false);
            }

            if (SettingsStore.OriginalPrefetcher >= 0)
            {
                GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", "EnablePrefetcher", SettingsStore.OriginalPrefetcher);
            }

            // Optimizaciones de juegos en ventana (DirectX)
            // Windows guarda este valor como cadena (p. ej. "SwapEffectUpgradeEnable=1;VRROptimizeEnable=0;").
            // Solo se revierte si el valor actual es un DWORD (lo escribio OPTIRIUM); una cadena del usuario no se borra ni se pisa.
            object rawDx = null;
            try
            {
                using (var kdx = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    if (kdx != null) rawDx = kdx.GetValue("DirectXUserGlobalSettings");
                }
            }
            catch { }
            string dxKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
            string sdx = rawDx as string;
            if (sdx != null)
            {
                // OPTIRIUM solo edita el indicador SwapEffectUpgradeEnable; el resto de opciones del usuario (VRR, Auto HDR...) se conserva.
                string restored = sdx;
                if (SettingsStore.OriginalWindowedOpt == 0 || SettingsStore.OriginalWindowedOpt == 1)
                {
                    string want = "SwapEffectUpgradeEnable=" + SettingsStore.OriginalWindowedOpt;
                    if (restored.Contains("SwapEffectUpgradeEnable=1")) restored = restored.Replace("SwapEffectUpgradeEnable=1", want);
                    else if (restored.Contains("SwapEffectUpgradeEnable=0")) restored = restored.Replace("SwapEffectUpgradeEnable=0", want);
                }
                else
                {
                    // El indicador no existia: se quita solo ese indicador.
                    restored = System.Text.RegularExpressions.Regex.Replace(restored, "SwapEffectUpgradeEnable=[01];?", "");
                }
                if (restored != sdx)
                {
                    if (string.IsNullOrWhiteSpace(restored.Trim(';')))
                        GamingPerformanceService.DeleteRegistryValue(Microsoft.Win32.Registry.CurrentUser, dxKey, "DirectXUserGlobalSettings");
                    else
                        GamingPerformanceService.SetRegistryString(Microsoft.Win32.Registry.CurrentUser, dxKey, "DirectXUserGlobalSettings", restored);
                }
            }
            else if (rawDx is int)
            {
                // Valor DWORD heredado de versiones anteriores de OPTIRIUM
                if (SettingsStore.OriginalWindowedOpt == -1)
                    GamingPerformanceService.DeleteRegistryValue(Microsoft.Win32.Registry.CurrentUser, dxKey, "DirectXUserGlobalSettings");
                else
                    GamingPerformanceService.SetRegistryDword(Microsoft.Win32.Registry.CurrentUser, dxKey, "DirectXUserGlobalSettings", SettingsStore.OriginalWindowedOpt);
            }

            // Restaurar NTFS Last Access, Exclusiones de Defender y Modo Baja Latencia
            await _gaming.SetNtfsLastAccessDisabledAsync(false);
            await _gaming.SetDeveloperDefenderExclusionsAsync(false);
            await _gaming.SetLowLatencyModeEnabledAsync(false);

            progress?.Report(50);

            // 3. Restaurar ajustes de Personalización de Windows 11
            await _customization.SetTakeOwnershipEnabledAsync(false);
            await _customization.SetCompactViewEnabledAsync(false);
            await _customization.SetLongPathsEnabledAsync(false);
            await _customization.SetDetailedBsodEnabledAsync(false);
            await _customization.SetUtcHwClockEnabledAsync(false);

            progress?.Report(70);

            // 4. Reactivar asistentes y telemetría (incluye Office AI, Paint AI, Click to Do, WPBT, BitLocker, WiFi-Sense)
            bool iaOk = await _iaPurge.RestoreAllDefaultsAsync();

            progress?.Report(85);

            // 5. Restaurar directiva de consumer features
            bool debloatOk = await _debloater.DisableConsumerFeaturesAsync(false);

            progress?.Report(100);

            bool allOk = svcOk && powerOk && dvrOk && transOk && contextMenuOk && endTaskOk && fileExtOk && menuDelayOk && iaOk && debloatOk;
            TraceLogger.Log("M0", "Reversión de directivas ejecutada", "Personalizado", allOk,
                "Directivas de IA, telemetría, SvcHost, gaming y personalización restablecidas a configuración oficial");

            return allOk;
        }

        public async Task<NativeProfileResult> ApplyNativeProfileAsync(string profileKey, IProgress<int> progress)
        {
            progress?.Report(5);
            // Asegurar que la línea base original del sistema quede registrada antes de cualquier modificación
            SmartSvcHostService.EnsureOriginalBaselineRecorded();

            var result = new NativeProfileResult { ProfileKey = profileKey ?? string.Empty };
            string key = (profileKey ?? string.Empty).ToLowerInvariant();

            async Task RunStep(string name, Task<bool> task)
            {
                try
                {
                    bool ok = await task;
                    if (ok)
                    {
                        result.AppliedDetails.Add(name);
                    }
                    else
                    {
                        result.Success = false;
                        result.FailedDetails.Add(name);
                    }
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.FailedDetails.Add(name + " (" + ex.Message + ")");
                }
            }

            if (key == "performance")
            {
                result.ProfileTitle = "Máximo Rendimiento";
                // Perfil Máximo Rendimiento: SvcHost adaptativo, plan máximo, menú clásico, sin animaciones/DVR, sin telemetría
                await RunStep("Umbral SvcHost adaptativo según RAM física", _svcHost.ApplyOptimizedThresholdAsync());
                progress?.Report(20);
                await RunStep("Plan de energía de Máximo Rendimiento", _svcHost.SetUltimatePerformancePowerPlanAsync(true));
                progress?.Report(35);
                await RunStep("Desactivar GameDVR y grabación en fondo", _svcHost.SetGameDvrDisabledAsync(true));
                await RunStep("Desactivar efectos de transparencia", _svcHost.SetTransparencyDisabledAsync(true));
                await RunStep("Menú contextual clásico de Windows 10", _svcHost.SetClassicContextMenuEnabledAsync(true));
                await RunStep("'Finalizar tarea' en barra de tareas", _svcHost.SetTaskbarEndTaskEnabledAsync(true));
                await RunStep("Mostrar extensiones de archivo", _svcHost.SetShowFileExtensionsAsync(true));
                await RunStep("Retardo de menús a 0 ms", _svcHost.SetMenuDelayOptimizedAsync(true));
                await RunStep("Fix MPO (Anti-stuttering GPU)", _gaming.SetMpoDisabledAsync(true));
                await RunStep("Latencia de ratón (10 ms, Raw input)", _gaming.SetMouseDelayOptimizedAsync(true));
                await RunStep("Optimización de red y Nagle (Ping bajo)", _gaming.SetNetworkThrottlingDisabledAsync(true));
                await RunStep("Algoritmo de Nagle desactivado", _gaming.SetNagleAlgorithmDisabledAsync(true));
                await RunStep("Límite de CPU de Defender al 25%", _gaming.SetDefenderCpuLimitedAsync(true));
                await RunStep("Cero latencia USB y PCIe ASPM", _gaming.SetDevicePowerSavingDisabledAsync(true));
                await RunStep("Desactivar CPU Power Throttling", _gaming.SetPowerThrottlingDisabledAsync(true));
                progress?.Report(55);

                await RunStep("Inhabilitar Microsoft Copilot", _iaPurge.SetCopilotDisabledAsync(true));
                await RunStep("Inhabilitar Windows Recall e IA", _iaPurge.SetRecallDisabledAsync(true));
                await RunStep("Desactivar bloqueo UCPD (Navegador libre)", _iaPurge.SetUcpdDisabledAsync(true));
                await RunStep("Desactivar Telemetría DiagTrack", _iaPurge.SetTelemetryDisabledAsync(true));
                await RunStep("Bloquear telemetría de terceros (NVIDIA, Adobe, VS Code)", _iaPurge.SetThirdPartyTelemetryDisabledAsync(true));
                await RunStep("Desactivar Widgets y Noticias MSN", _iaPurge.SetWidgetsDisabledAsync(true));
                await RunStep("Optimizar servicios en segundo plano", _iaPurge.SetBackgroundServicesOptimizedAsync(true));
                await RunStep("Optimizar procesos en segundo plano de Edge", _iaPurge.SetEdgeBackgroundModeDisabledAsync(true));
                await RunStep("Optimizar servicios Xbox a bajo demanda", _iaPurge.SetXboxServicesOptimizedAsync(true));
                progress?.Report(80);

                long tempBytes = await _debloater.CleanTemporaryFilesAsync();
                result.AppliedDetails.Add(string.Format("Archivos temporales depurados ({0:0.0} MB)", tempBytes / (1024.0 * 1024.0)));
                await RunStep("Bloqueo de apps patrocinadas (Consumer Features)", _debloater.DisableConsumerFeaturesAsync(true));
                progress?.Report(100);

                TraceLogger.Log("Profile", "Perfil Nativo: Máximo Rendimiento", "n/a", result.Success,
                    string.Format("{0} aplicados, {1} restricciones", result.AppliedDetails.Count, result.FailedDetails.Count));
                return result;
            }
            else if (key == "balanced")
            {
                result.ProfileTitle = "Equilibrado";
                // Perfil Equilibrado: Delivery Optimization, Servicios de fondo, sugerencias/anuncios, temporales
                await RunStep("Delivery Optimization en modo 'Solo HTTP'", _iaPurge.SetDeliveryOptimizationDisabledAsync(true));
                progress?.Report(30);
                await RunStep("Servicios en segundo plano a bajo demanda", _iaPurge.SetBackgroundServicesOptimizedAsync(true));
                await RunStep("Inhabilitar anuncios dirigidos e identificador", _iaPurge.SetTargetAdsDisabledAsync(true));
                await RunStep("Desactivar historial de actividades en la nube", _iaPurge.SetActivityHistoryDisabledAsync(true));
                await RunStep("Desactivar avisos de comentarios y feedback", _iaPurge.SetFeedbackNagDisabledAsync(true));
                await RunStep("Optimizar procesos en segundo plano de Edge", _iaPurge.SetEdgeBackgroundModeDisabledAsync(true));
                progress?.Report(70);

                long tempBytes = await _debloater.CleanTemporaryFilesAsync();
                result.AppliedDetails.Add(string.Format("Archivos temporales depurados ({0:0.0} MB)", tempBytes / (1024.0 * 1024.0)));
                long browserBytes = await _debloater.CleanBrowserCacheAsync();
                result.AppliedDetails.Add(string.Format("Caché de navegadores web purgada ({0:0.0} MB)", browserBytes / (1024.0 * 1024.0)));
                progress?.Report(100);

                TraceLogger.Log("Profile", "Perfil Nativo: Equilibrado", "n/a", result.Success,
                    string.Format("{0} aplicados, {1} restricciones", result.AppliedDetails.Count, result.FailedDetails.Count));
                return result;
            }
            else if (key == "privacy")
            {
                result.ProfileTitle = "Privacidad Estricta";
                // Perfil Privacidad Estricta: Copilot, Recall, Widgets, Bing, Telemetría, Anuncios, Feedback
                await RunStep("Inhabilitar Microsoft Copilot", _iaPurge.SetCopilotDisabledAsync(true));
                await RunStep("Inhabilitar Windows Recall e indexación IA", _iaPurge.SetRecallDisabledAsync(true));
                await RunStep("Desactivar Widgets y Noticias MSN", _iaPurge.SetWidgetsDisabledAsync(true));
                progress?.Report(35);
                await RunStep("Desactivar Telemetría DiagTrack", _iaPurge.SetTelemetryDisabledAsync(true));
                await RunStep("Búsqueda web Bing en menú Inicio desactivada", _iaPurge.SetBingSearchTelemetryDisabledAsync(true));
                await RunStep("Inhabilitar anuncios dirigidos", _iaPurge.SetTargetAdsDisabledAsync(true));
                await RunStep("Desactivar historial en la nube", _iaPurge.SetActivityHistoryDisabledAsync(true));
                await RunStep("Desactivar avisos de comentarios y feedback", _iaPurge.SetFeedbackNagDisabledAsync(true));
                await RunStep("Desactivar telemetría de tecleo y escritura", _iaPurge.SetTypingTelemetryDisabledAsync(true));
                await RunStep("Bloquear sugerencias y promociones del sistema", _iaPurge.SetWindowsSuggestionsDisabledAsync(true));
                await RunStep("Bloquear telemetría de terceros (NVIDIA, Adobe, VS Code, CCleaner)", _iaPurge.SetThirdPartyTelemetryDisabledAsync(true));
                await RunStep("Inhabilitar IA en Paint y Office 365", _iaPurge.SetPaintAiDisabledAsync(true));
                await RunStep("Desactivar Click to Do y Windows AI Fabric", _iaPurge.SetClickToDoAndAgentConnectorsDisabledAsync(true));
                await RunStep("Prevenir encriptación forzada BitLocker", _iaPurge.SetBitLockerAutoEncryptionPreventedAsync(true));
                await RunStep("Desactivar inyección de ejecutables UEFI (WPBT)", _iaPurge.SetWpbtExecutionDisabledAsync(true));
                await RunStep("Inhabilitar WiFi-Sense", _iaPurge.SetWiFiSenseDisabledAsync(true));
                progress?.Report(75);

                long tempBytes = await _debloater.CleanTemporaryFilesAsync();
                result.AppliedDetails.Add(string.Format("Archivos temporales depurados ({0:0.0} MB)", tempBytes / (1024.0 * 1024.0)));
                long browserBytes = await _debloater.CleanBrowserCacheAsync();
                result.AppliedDetails.Add(string.Format("Caché de navegadores web purgada ({0:0.0} MB)", browserBytes / (1024.0 * 1024.0)));
                await RunStep("Bloqueo de apps patrocinadas (Consumer Features)", _debloater.DisableConsumerFeaturesAsync(true));
                progress?.Report(100);

                TraceLogger.Log("Profile", "Perfil Nativo: Privacidad Estricta", "n/a", result.Success,
                    string.Format("{0} aplicados, {1} restricciones", result.AppliedDetails.Count, result.FailedDetails.Count));
                return result;
            }

            result.Success = false;
            result.FailedDetails.Add("Perfil desconocido: " + profileKey);
            return result;
        }
    }
}
