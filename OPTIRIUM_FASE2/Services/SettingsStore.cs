using System;
using System.Collections.Generic;
using System.IO;

namespace OPTIRIUM_FASE2.Services
{
    /// <summary>
    /// Guarda preferencias de usuario y la línea base de configuración original de Windows
    /// para permitir una restauración exacta (Rollback) sin alterar preferencias previas del usuario.
    /// Archivo: %AppData%\OPTIRIUM\settings.ini
    /// </summary>
    public static class SettingsStore
    {
        private static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OPTIRIUM", "settings.ini"); }
        }

        public static bool Dark = true;
        public static bool FollowSystem = true;
        public static bool AutoCheckUpdates = false;

        // Línea base del sistema antes de optimizaciones
        public static bool HasBaselineSaved = false;
        public static string OriginalPowerSchemeGuid = string.Empty;
        public static string DuplicatedUltimatePlanGuid = string.Empty;
        public static uint OriginalSvcHostThresholdKB = 3670016; // 3.5 GB default
        public static int OriginalGameDvrEnabled = 1;
        public static int OriginalTransparencyEnabled = 1;

        // Registro de políticas preexistentes de directiva (-1 indica que no existía antes de OPTIRIUM)
        public static int OriginalConsumerFeaturesPolicy = -1;
        public static int OriginalGameDvrPolicy = -1;
        public static int OriginalTelemetryPolicy = -1;

        // Registro de configuraciones de rendimiento y gaming (-1 indica no definido / valor de fábrica)
        public static int OriginalHagsMode = -1;
        public static int OriginalGameMode = -1;
        public static int OriginalHibernate = -1;
        public static int OriginalPrefetcher = -1;
        public static int OriginalVbs = -1;
        public static int OriginalHvci = -1;
        public static int OriginalSysMain = -1;
        public static int OriginalWindowedOpt = -1;
        public static int OriginalMpo = -1;
        public static int OriginalUsbSuspend = -1;
        public static int OriginalPcieLinkState = -1;
        public static int OriginalPowerThrottling = -1;
        public static int OriginalUcpd = -1;
        public static int OriginalFeatureUpdateDefer = -1;
        public static int OriginalNtfsLastAccess = -1;
        public static int OriginalDeveloperDefenderExclusions = -1;
        public static int OriginalGlobalTimer = -1;
        public static int OriginalPrioritySeparation = -1;

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2) continue;
                    string k = parts[0].Trim();
                    string v = parts[1].Trim();

                    if (k == "dark") { if (bool.TryParse(v, out bool b)) Dark = b; }
                    else if (k == "followSystem") { if (bool.TryParse(v, out bool b)) FollowSystem = b; }
                    else if (k == "hasBaseline") { if (bool.TryParse(v, out bool b)) HasBaselineSaved = b; }
                    else if (k == "origPowerGuid") OriginalPowerSchemeGuid = v;
                    else if (k == "dupUltimateGuid") DuplicatedUltimatePlanGuid = v;
                    else if (k == "origSvcHostThreshold")
                    {
                        if (uint.TryParse(v, out uint u))
                        {
                            // Sanitización: si la línea base guardada es >= 8 GB, proviene de una optimización previa contaminada
                            OriginalSvcHostThresholdKB = (u > 3670016) ? 3670016 : u;
                        }
                    }
                    else if (k == "origGameDvr") { if (int.TryParse(v, out int i)) OriginalGameDvrEnabled = i; }
                    else if (k == "origTransparency") { if (int.TryParse(v, out int i)) OriginalTransparencyEnabled = i; }
                    else if (k == "origConsumerPolicy") { if (int.TryParse(v, out int i)) OriginalConsumerFeaturesPolicy = i; }
                    else if (k == "origGameDvrPolicy") { if (int.TryParse(v, out int i)) OriginalGameDvrPolicy = i; }
                    else if (k == "origTelemetryPolicy") { if (int.TryParse(v, out int i)) OriginalTelemetryPolicy = i; }
                    else if (k == "origHagsMode") { if (int.TryParse(v, out int i)) OriginalHagsMode = i; }
                    else if (k == "origGameMode") { if (int.TryParse(v, out int i)) OriginalGameMode = i; }
                    else if (k == "origHibernate") { if (int.TryParse(v, out int i)) OriginalHibernate = i; }
                    else if (k == "origPrefetcher") { if (int.TryParse(v, out int i)) OriginalPrefetcher = i; }
                    else if (k == "origVbs") { if (int.TryParse(v, out int i)) OriginalVbs = i; }
                    else if (k == "origHvci") { if (int.TryParse(v, out int i)) OriginalHvci = i; }
                    else if (k == "origSysMain") { if (int.TryParse(v, out int i)) OriginalSysMain = i; }
                    else if (k == "origWindowedOpt") { if (int.TryParse(v, out int i)) OriginalWindowedOpt = i; }
                    else if (k == "origMpo") { if (int.TryParse(v, out int i)) OriginalMpo = i; }
                    else if (k == "origUsbSuspend") { if (int.TryParse(v, out int i)) OriginalUsbSuspend = i; }
                    else if (k == "origPcieLinkState") { if (int.TryParse(v, out int i)) OriginalPcieLinkState = i; }
                    else if (k == "origPowerThrottling") { if (int.TryParse(v, out int i)) OriginalPowerThrottling = i; }
                    else if (k == "origUcpd") { if (int.TryParse(v, out int i)) OriginalUcpd = i; }
                    else if (k == "origFeatureUpdateDefer") { if (int.TryParse(v, out int i)) OriginalFeatureUpdateDefer = i; }
                    else if (k == "origNtfsLastAccess") { if (int.TryParse(v, out int i)) OriginalNtfsLastAccess = i; }
                    else if (k == "origDevDefender") { if (int.TryParse(v, out int i)) OriginalDeveloperDefenderExclusions = i; }
                    else if (k == "origGlobalTimer") { if (int.TryParse(v, out int i)) OriginalGlobalTimer = i; }
                    else if (k == "origPrioritySep") { if (int.TryParse(v, out int i)) OriginalPrioritySeparation = i; }
                    else if (k == "autoCheckUpdates") { if (bool.TryParse(v, out bool b)) AutoCheckUpdates = b; }
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var lines = new List<string>
                {
                    "dark=" + Dark,
                    "followSystem=" + FollowSystem,
                    "hasBaseline=" + HasBaselineSaved,
                    "origPowerGuid=" + OriginalPowerSchemeGuid,
                    "dupUltimateGuid=" + DuplicatedUltimatePlanGuid,
                    "origSvcHostThreshold=" + OriginalSvcHostThresholdKB,
                    "origGameDvr=" + OriginalGameDvrEnabled,
                    "origTransparency=" + OriginalTransparencyEnabled,
                    "origConsumerPolicy=" + OriginalConsumerFeaturesPolicy,
                    "origGameDvrPolicy=" + OriginalGameDvrPolicy,
                    "origTelemetryPolicy=" + OriginalTelemetryPolicy,
                    "origHagsMode=" + OriginalHagsMode,
                    "origGameMode=" + OriginalGameMode,
                    "origHibernate=" + OriginalHibernate,
                    "origPrefetcher=" + OriginalPrefetcher,
                    "origVbs=" + OriginalVbs,
                    "origHvci=" + OriginalHvci,
                    "origSysMain=" + OriginalSysMain,
                    "origWindowedOpt=" + OriginalWindowedOpt,
                    "origMpo=" + OriginalMpo,
                    "origUsbSuspend=" + OriginalUsbSuspend,
                    "origPcieLinkState=" + OriginalPcieLinkState,
                    "origPowerThrottling=" + OriginalPowerThrottling,
                    "origUcpd=" + OriginalUcpd,
                    "origFeatureUpdateDefer=" + OriginalFeatureUpdateDefer,
                    "origNtfsLastAccess=" + OriginalNtfsLastAccess,
                    "origDevDefender=" + OriginalDeveloperDefenderExclusions,
                    "origGlobalTimer=" + OriginalGlobalTimer,
                    "origPrioritySep=" + OriginalPrioritySeparation,
                    "autoCheckUpdates=" + AutoCheckUpdates
                };
                File.WriteAllLines(FilePath, lines);
            }
            catch { }
        }

        public static void ClearBaseline()
        {
            HasBaselineSaved = false;
            OriginalPowerSchemeGuid = string.Empty;
            OriginalSvcHostThresholdKB = 3670016;
            OriginalGameDvrEnabled = 1;
            OriginalTransparencyEnabled = 1;
            OriginalConsumerFeaturesPolicy = -1;
            OriginalGameDvrPolicy = -1;
            OriginalTelemetryPolicy = -1;
            OriginalHagsMode = -1;
            OriginalGameMode = -1;
            OriginalHibernate = -1;
            OriginalPrefetcher = -1;
            OriginalVbs = -1;
            OriginalHvci = -1;
            OriginalSysMain = -1;
            OriginalWindowedOpt = -1;
            OriginalMpo = -1;
            OriginalUsbSuspend = -1;
            OriginalPcieLinkState = -1;
            OriginalPowerThrottling = -1;
            OriginalUcpd = -1;
            OriginalFeatureUpdateDefer = -1;
            OriginalNtfsLastAccess = -1;
            OriginalDeveloperDefenderExclusions = -1;
            OriginalGlobalTimer = -1;
            OriginalPrioritySeparation = -1;
            Save();
        }
    }
}
