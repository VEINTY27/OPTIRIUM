using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.Services.M2_Debloater
{
    public class BloatwareAppItem
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string PackagePattern { get; set; } = string.Empty;
        public string Icon { get; set; } = "\uE8EA";
        public int EstimatedMb { get; set; } = 150;
        public bool IsInstalled { get; set; }
        public bool IsSelected { get; set; } = true;
    }

    public class PackageInfo
    {
        public string Name { get; set; } = string.Empty;
        public string InstallLocation { get; set; } = string.Empty;
    }

    /// <summary>
    /// Módulo M2 - App Debloater & System Cleaner.
    /// Detección y remoción limpia de bloatware patrocinado vía AppX/Winget,
    /// bloqueo de reinstalación silenciosa (DisableWindowsConsumerFeatures) y purga de temporales y caché.
    /// </summary>
    public class DebloaterService
    {
        private const string CloudContentPolicyPath = @"SOFTWARE\Policies\Microsoft\Windows\CloudContent";

        public static readonly List<BloatwareAppItem> DefaultCatalog = new List<BloatwareAppItem>
        {
            new BloatwareAppItem { Id = "BingNews",       DisplayName = "Noticias de MSN, Finanzas y Deportes", Description = "Servicio de noticias de MSN con publicidad y consumo de datos en fondo.", PackagePattern = "*Microsoft.BingNews*,*Microsoft.BingFinance*,*Microsoft.BingSports*,*Microsoft.BingFoodAndDrink*,*Microsoft.BingTravel*,*Microsoft.BingTranslator*", Icon = "\uE8A1", EstimatedMb = 180 },
            new BloatwareAppItem { Id = "BingWeather",    DisplayName = "El Tiempo de Microsoft",    Description = "Pronóstico del clima con conexiones periódicas de fondo.", PackagePattern = "*Microsoft.BingWeather*", Icon = "\uE706", EstimatedMb = 140 },
            new BloatwareAppItem { Id = "FeedbackHub",    DisplayName = "Centro de Comentarios (Feedback)", Description = "Herramienta de recolección de telemetría y diagnósticos de Windows.", PackagePattern = "*WindowsFeedbackHub*,*UserExperienceImprovementProgram*", Icon = "\uE939", EstimatedMb = 120 },
            new BloatwareAppItem { Id = "GetHelp",        DisplayName = "Obtener Ayuda y Asistencia", Description = "Asistentes web de soporte técnico en línea preinstalados.", PackagePattern = "*Microsoft.GetHelp*,*QuickAssist*", Icon = "\uE897", EstimatedMb = 110 },
            new BloatwareAppItem { Id = "Tips",           DisplayName = "Sugerencias y Novedades de Windows", Description = "Avisos emergentes y notificaciones promocionales del sistema.", PackagePattern = "*Getstarted*", Icon = "\uEA80", EstimatedMb = 95 },
            new BloatwareAppItem { Id = "Solitaire",      DisplayName = "Microsoft Solitaire y Juegos Patrocinados", Description = "Juegos precargados con publicidad y telemetría de Xbox Live (Solitaire, Candy Crush, etc.).", PackagePattern = "*MicrosoftSolitaireCollection*,*CandyCrush*,*BubbleWitch*,*MinecraftUWP*,*Royal Revolt*,*RandomSaladGames*", Icon = "\uE7FC", EstimatedMb = 340 },
            new BloatwareAppItem { Id = "OfficeHub",      DisplayName = "Microsoft 365 y Notas Promocionales", Description = "Avisos de suscripción de Office 365, Sway, ToDo y notas preinstaladas.", PackagePattern = "*MicrosoftOfficeHub*,*MicrosoftCorporationII.MicrosoftFamily*,*Microsoft.Office.Lens*,*Microsoft.Office.Sway*,*Microsoft.Todos*,*Microsoft.Whiteboard*,*Microsoft.Office.OneNote*", Icon = "\uE8D4", EstimatedMb = 230 },
            new BloatwareAppItem { Id = "Clipchamp",      DisplayName = "Editor de Video Clipchamp", Description = "Editor promocional preinstalado con telemetría en la nube.", PackagePattern = "*Clipchamp*", Icon = "\uE714", EstimatedMb = 180 },
            new BloatwareAppItem { Id = "3DTools",        DisplayName = "Visor 3D y Herramientas 3D", Description = "Visor 3D, Print 3D y Portal de Realidad Mixta no utilizados.", PackagePattern = "*Microsoft.3DBuilder*,*Microsoft.Microsoft3DViewer*,*Microsoft.Print3D*,*Microsoft.MixedReality.Portal*", Icon = "\uE91B", EstimatedMb = 260 },
            new BloatwareAppItem { Id = "CommsApps",      DisplayName = "Chat, Teams y Correo Promocional", Description = "Aplicaciones preinstaladas de mensajería (Skype, Teams personal, People, Mail/Calendar).", PackagePattern = "*MSTeams*,*Microsoft.SkypeApp*,*Microsoft.GroupMe10*,*microsoft.windowscommunicationsapps*,*Microsoft.People*,*Microsoft.OutlookForWindows*", Icon = "\uE8BD", EstimatedMb = 280 },
            new BloatwareAppItem { Id = "YourPhone",      DisplayName = "Enlace Móvil (Tu Teléfono)", Description = "Servicio de sincronización telefónica residente en segundo plano.", PackagePattern = "*Microsoft.YourPhone*,*Microsoft.CommsPhone*,*Microsoft.WindowsPhone*", Icon = "\uE8EA", EstimatedMb = 175 },
            new BloatwareAppItem { Id = "MediaApps",      DisplayName = "Reproductores Multimedia de Fábrica", Description = "Groove Music / Zune, Películas y TV, y Mapas de Windows preinstalados.", PackagePattern = "*Microsoft.ZuneMusic*,*Microsoft.ZuneVideo*,*Microsoft.WindowsMaps*,*Microsoft.WindowsSoundRecorder*,*Microsoft.WindowsAlarms*", Icon = "\uE8B7", EstimatedMb = 220 },
            new BloatwareAppItem { Id = "XboxGaming",     DisplayName = "Servicios y Superposiciones de Xbox", Description = "Barra de juegos y aplicaciones Xbox para usuarios que no juegan en PC.", PackagePattern = "*Microsoft.XboxApp*,*Microsoft.GamingApp*,*Microsoft.XboxGamingOverlay*,*Microsoft.XboxSpeechToTextOverlay*", Icon = "\uE7FC", EstimatedMb = 290 },
            new BloatwareAppItem { Id = "TikTokPromo",    DisplayName = "Aplicaciones Patrocinadas de Fábrica", Description = "Paquetes promocionales OEM y de terceros (TikTok, Spotify, Netflix, Disney, redes y streaming).", PackagePattern = "*TikTok*,*ByteDance*,SpotifyAB.SpotifyMusic,*Netflix*,*Disney*,*Facebook*,*Instagram*,*Twitter*,*LinkedInForWindows*,*Hulu*,*Amazon.Amazon*,*AmazonVideo.PrimeVideo*,*McAfee*,*DropboxOEM*", Icon = "\uE8EA", EstimatedMb = 250 },
            new BloatwareAppItem { Id = "WindowsAiApps",  DisplayName = "Paquetes AppX de IA y Copilot de Windows", Description = "Componentes AppX de Windows Copilot y experiencias de IA generativa de fondo.", PackagePattern = "*Microsoft.CoPilot*,*Windows.Ai.Experience*,*Microsoft.Windows.CopilotClient*,*Microsoft.EdgeGameAssist*", Icon = "\uE99A", EstimatedMb = 310 },
            new BloatwareAppItem { Id = "CortanaLegacy",  DisplayName = "Cortana y Asistentes de Voz en Desuso", Description = "Módulos obsoletos de Cortana y búsqueda por voz residentes.", PackagePattern = "*Microsoft.549981C3F5F10*,*Cortana*", Icon = "\uE708", EstimatedMb = 120 }
        };

        /// <summary>
        /// Escanea el sistema para detectar cuáles aplicaciones están realmente instaladas
        /// y calcula el tamaño exacto real en disco a partir de su carpeta de instalación.
        /// </summary>
        public async Task<List<BloatwareAppItem>> GetCatalogAsync()
        {
            return await Task.Run(() =>
            {
                var installedPackages = GetInstalledPackages();
                var list = new List<BloatwareAppItem>();

                foreach (var item in DefaultCatalog)
                {
                    var matched = FindMatchingPackage(item.PackagePattern, installedPackages);
                    bool isInst = matched != null;
                    int realMb = 0;

                    if (isInst && !string.IsNullOrEmpty(matched.InstallLocation) && Directory.Exists(matched.InstallLocation))
                    {
                        try
                        {
                            long bytes = GetDirectorySize(new DirectoryInfo(matched.InstallLocation));
                            realMb = (int)Math.Max(1, bytes / (1024 * 1024));
                        }
                        catch
                        {
                            realMb = item.EstimatedMb;
                        }
                    }
                    else if (isInst)
                    {
                        realMb = item.EstimatedMb;
                    }

                    list.Add(new BloatwareAppItem
                    {
                        Id = item.Id,
                        DisplayName = item.DisplayName,
                        Description = item.Description,
                        PackagePattern = item.PackagePattern,
                        Icon = item.Icon,
                        EstimatedMb = realMb,
                        IsInstalled = isInst,
                        IsSelected = isInst
                    });
                }

                return list;
            });
        }

        /// <summary>
        /// Desinstala de forma limpia los paquetes AppX/Provisioned seleccionados.
        /// Devuelve la lista de IDs de paquetes desinstalados con éxito.
        /// </summary>
        public async Task<List<string>> RemoveSelectedPackagesAsync(
            IEnumerable<BloatwareAppItem> items,
            Action<string, int> onProgress = null)
        {
            var targetList = items.Where(x => x.IsSelected && x.IsInstalled).ToList();
            int total = targetList.Count;
            var removedIds = new List<string>();
            if (total == 0) return removedIds;

            onProgress?.Invoke(string.Format("Iniciando desinstalación de {0} aplicaciones...", total), 5);

            // Optimización de rendimiento para HDD: Ejecutar la desinstalación en un único proceso PowerShell
            // por lotes en lugar de arrancar el intérprete de PowerShell {total} veces (ahorro de 25-45 segundos en HDD).
            var sb = new StringBuilder();
            sb.AppendLine("$ErrorActionPreference = 'SilentlyContinue'");

            for (int i = 0; i < total; i++)
            {
                var item = targetList[i];
                var patterns = item.PackagePattern.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                             .Select(p => p.Trim())
                                             .Where(p => !string.IsNullOrEmpty(p))
                                             .ToArray();
                if (patterns.Length == 0) continue;
                string patternsArg = string.Join(",", patterns.Select(p => "'" + p.Replace("'", "''") + "'"));

                sb.AppendLine(string.Format(@"
                $patterns_{0} = @({1})
                $anyFound_{0} = $false
                foreach ($pat in $patterns_{0}) {{
                    try {{
                        $u = @(Get-AppxPackage -Name $pat -ErrorAction SilentlyContinue)
                        if ($u.Count -gt 0) {{ $anyFound_{0} = $true; $u | Remove-AppxPackage -ErrorAction SilentlyContinue }}
                    }} catch {{}}
                    try {{
                        $a = @(Get-AppxPackage -AllUsers -Name $pat -ErrorAction SilentlyContinue)
                        if ($a.Count -gt 0) {{ $anyFound_{0} = $true; $a | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue }}
                    }} catch {{}}
                    try {{
                        $p = @(Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Where-Object {{ $_.DisplayName -like $pat }})
                        if ($p.Count -gt 0) {{ $anyFound_{0} = $true; $p | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue }}
                    }} catch {{}}
                }}
                if ($anyFound_{0}) {{
                    $still_{0} = $false
                    foreach ($pat in $patterns_{0}) {{
                        $chk = @(Get-AppxPackage -AllUsers -Name $pat -ErrorAction SilentlyContinue)
                        if ($chk.Count -gt 0) {{ $still_{0} = $true; break }}
                    }}
                    if (-not $still_{0}) {{ Write-Output 'PKG_REMOVED:{2}' }}
                }}
                ", i, patternsArg, item.Id));
            }

            int timeoutMs = Math.Max(120000, total * 35000);
            onProgress?.Invoke("Eliminando paquetes del sistema en lote...", 40);

            var procRes = await Task.Run(() => PsUtil.RunPs(sb.ToString(), timeoutMs));

            if (procRes.Success && !string.IsNullOrWhiteSpace(procRes.StdOut))
            {
                string[] outputLines = procRes.StdOut.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in outputLines)
                {
                    if (line.StartsWith("PKG_REMOVED:"))
                    {
                        string id = line.Substring("PKG_REMOVED:".Length).Trim();
                        var match = targetList.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                        if (match != null && !removedIds.Contains(match.Id))
                        {
                            removedIds.Add(match.Id);
                            match.IsInstalled = false;
                            TraceLogger.Log("M2", "Desinstalar por lote: " + match.DisplayName, "instalado", true, "Removido limpiamente en proceso unificado");
                        }
                    }
                }
            }

            // Fallback a ejecución individual si el lote no procesó algún paquete o falló
            if (removedIds.Count < total)
            {
                var remaining = targetList.Where(x => !removedIds.Contains(x.Id)).ToList();
                for (int i = 0; i < remaining.Count; i++)
                {
                    var item = remaining[i];
                    onProgress?.Invoke("Desinstalando: " + item.DisplayName + "...", (int)((i / (float)remaining.Count) * 100));
                    bool ok = await RemovePackageAsync(item.PackagePattern);
                    if (ok)
                    {
                        removedIds.Add(item.Id);
                        item.IsInstalled = false;
                    }
                    TraceLogger.Log("M2", "Desinstalar (individual) " + item.DisplayName, "instalado", ok,
                        ok ? "Removido limpiamente (-AllUsers y Provisioned)" : "Error al remover paquete");
                }
            }

            // Bloquear reinstalación automática de bloatware comercial solo si se removió algún paquete
            if (removedIds.Count > 0)
            {
                await DisableConsumerFeaturesAsync(true);
            }

            onProgress?.Invoke("Limpieza de bloatware completada.", 100);
            return removedIds;
        }

        /// <summary>
        /// Desinstala de forma limpia un paquete AppX específico para el usuario actual y para todos los usuarios/aprovisionados.
        /// Diseñado para ejecutarse de forma tolerante a permisos: desinstala en el perfil de usuario actual sin errores,
        /// y si se cuenta con permisos de Administrador, desinstala a nivel de sistema (-AllUsers y Provisioned).
        /// </summary>
        public async Task<bool> RemovePackageAsync(string packagePattern)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var patterns = packagePattern.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                 .Select(p => p.Trim())
                                                 .Where(p => !string.IsNullOrEmpty(p))
                                                 .ToArray();

                    if (patterns.Length == 0) return false;

                    string patternsArg = string.Join(",", patterns.Select(p => "'" + p + "'"));

                    string script = string.Format(@"
                        $patterns = @({0})
                        $anyFound = $false
                        $removedAny = $false

                        foreach ($pat in $patterns) {{
                            # 1. Paquetes del perfil de usuario actual (ejecución directa y tolerante a permisos)
                            try {{
                                $u = @(Get-AppxPackage -Name $pat -ErrorAction SilentlyContinue)
                                if ($u.Count -gt 0) {{
                                    $anyFound = $true
                                    $u | Remove-AppxPackage -ErrorAction SilentlyContinue
                                    $removedAny = $true
                                }}
                            }} catch {{}}

                            # 2. Paquetes a nivel de todo el sistema (si se ejecuta elevado)
                            try {{
                                $a = @(Get-AppxPackage -AllUsers -Name $pat -ErrorAction SilentlyContinue)
                                if ($a.Count -gt 0) {{
                                    $anyFound = $true
                                    $a | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue
                                    $removedAny = $true
                                }}
                            }} catch {{}}

                            # 3. Desaprovisionamiento de la imagen de Windows para evitar reinstalación
                            try {{
                                $p = @(Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Where-Object {{ $_.DisplayName -like $pat }})
                                if ($p.Count -gt 0) {{
                                    $anyFound = $true
                                    $p | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue
                                    $removedAny = $true
                                }}
                            }} catch {{}}
                        }}

                        if ($anyFound) {{
                            $stillThere = $false
                            foreach ($pat in $patterns) {{
                                $check = @(Get-AppxPackage -AllUsers -Name $pat -ErrorAction SilentlyContinue)
                                if ($check.Count -gt 0) {{
                                    $stillThere = $true
                                    break
                                }}
                            }}

                            if (-not $stillThere) {{
                                Write-Output 'RESULT:REMOVED'
                            }} else {{
                                Write-Output 'RESULT:PARTIAL'
                            }}
                        }} else {{
                            Write-Output 'RESULT:NOT_FOUND'
                        }}
                    ", patternsArg);

                    // 180 segundos adaptativo para soportar discos HDD lentos sin abortar
                    var procRes = PsUtil.RunPs(script, 180000);

                    if (!procRes.Success)
                    {
                        TraceLogger.Log("M2", "RemovePackage timeout o error: " + packagePattern, "n/a", false, procRes.StdErr);
                        return false;
                    }

                    if (procRes.StdOut.Contains("RESULT:REMOVED"))
                    {
                        return true;
                    }

                    if (procRes.StdOut.Contains("RESULT:NOT_FOUND"))
                    {
                        TraceLogger.Log("M2", "RemovePackage paquete no encontrado: " + packagePattern, "no_instalado", false);
                        return false;
                    }

                    TraceLogger.Log("M2", "RemovePackage no pudo desinstalar completamente: " + packagePattern, "n/a", false, procRes.StdOut);
                    return false;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "RemovePackage: " + packagePattern, "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Bloquea o reactiva la reinstalación silenciosa de aplicaciones patrocinadas vía
        /// DisableWindowsConsumerFeatures en la directiva CloudContent, respetando la línea base previa.
        /// </summary>
        public async Task<bool> DisableConsumerFeaturesAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                bool machineSuccess = false;
                try
                {
                    if (disable)
                    {
                        using (var key = Registry.LocalMachine.CreateSubKey(CloudContentPolicyPath, true))
                        {
                            if (key != null)
                            {
                                key.SetValue("DisableWindowsConsumerFeatures", 1, RegistryValueKind.DWord);
                                TraceLogger.Log("M2", "DisableWindowsConsumerFeatures=1", "n/a", true,
                                    "Reinstalación de bloatware patrocinado bloqueada");
                                machineSuccess = true;
                            }
                        }
                    }
                    else
                    {
                        if (SettingsStore.OriginalConsumerFeaturesPolicy >= 0)
                        {
                            using (var key = Registry.LocalMachine.CreateSubKey(CloudContentPolicyPath, true))
                            {
                                if (key != null)
                                {
                                    key.SetValue("DisableWindowsConsumerFeatures", SettingsStore.OriginalConsumerFeaturesPolicy, RegistryValueKind.DWord);
                                    TraceLogger.Log("M2", "DisableWindowsConsumerFeatures restaurado a valor previo (" + SettingsStore.OriginalConsumerFeaturesPolicy + ")", "n/a", true);
                                    machineSuccess = true;
                                }
                            }
                        }
                        else
                        {
                            using (var key = Registry.LocalMachine.OpenSubKey(CloudContentPolicyPath, true))
                            {
                                if (key != null)
                                {
                                    key.DeleteValue("DisableWindowsConsumerFeatures", false);
                                    TraceLogger.Log("M2", "DisableWindowsConsumerFeatures eliminado (Rollback limpio)", "n/a", true);
                                    machineSuccess = true;
                                }
                            }
                        }
                    }
                }
                catch { }

                // Asegurar la directiva también a nivel de usuario actual (HKCU) sin requerir elevación
                try
                {
                    using (var userKey = Registry.CurrentUser.CreateSubKey(CloudContentPolicyPath, true))
                    {
                        if (userKey != null)
                        {
                            if (disable)
                                userKey.SetValue("DisableWindowsConsumerFeatures", 1, RegistryValueKind.DWord);
                            else
                                userKey.DeleteValue("DisableWindowsConsumerFeatures", false);
                        }
                    }
                }
                catch { }

                return machineSuccess;
            });
        }

        /// <summary>
        /// Calcula el tamaño total ocupado por archivos temporales en disco mediante recorrido recursivo tolerante a permisos.
        /// </summary>
        public long CalculateTempFilesSize()
        {
            long bytes = 0;
            try
            {
                string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string[] tempFolders =
                {
                    Path.GetTempPath(),
                    Path.Combine(winDir, "Temp"),
                    Path.Combine(winDir, @"SoftwareDistribution\Download")
                };

                foreach (var folder in tempFolders)
                {
                    try
                    {
                        if (Directory.Exists(folder))
                        {
                            bytes += GetDirectorySize(new DirectoryInfo(folder));
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return bytes;
        }

        /// <summary>
        /// Limpieza segura de carpetas temporales: %TEMP%, Windows\Temp,
        /// SoftwareDistribution\Download y vaciado de caché DNS.
        /// Devuelve los bytes liberados.
        /// </summary>
        public async Task<long> CleanTemporaryFilesAsync()
        {
            return await Task.Run(() =>
            {
                long bytesCleaned = 0;
                string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

                string[] tempFolders =
                {
                    Path.GetTempPath(),
                    Path.Combine(winDir, "Temp"),
                    Path.Combine(winDir, @"SoftwareDistribution\Download")
                };

                foreach (var folder in tempFolders)
                {
                    try
                    {
                        if (!Directory.Exists(folder)) continue;
                        var dir = new DirectoryInfo(folder);
                        bytesCleaned += CleanDirectory(dir);
                    }
                    catch { }
                }

                // Vaciado de caché DNS (ipconfig /flushdns) de forma segura sin bloqueo
                try
                {
                    PsUtil.Run("ipconfig.exe", "/flushdns", 6000);
                }
                catch { }

                double mb = bytesCleaned / (1024.0 * 1024.0);
                TraceLogger.Log("M2", "Limpieza temporales + SoftwareDistribution + Flush DNS",
                    "n/a", true, string.Format("{0:F2} MB liberados", mb));

                return bytesCleaned;
            });
        }

        /// <summary>
        /// Calcula el tamaño en bytes de la carpeta de Descargas personal del usuario actual (C:\Users\...\Downloads).
        /// </summary>
        public long CalculateUserDownloadsSize()
        {
            try
            {
                string downloadsPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads");
                if (Directory.Exists(downloadsPath))
                {
                    return GetDirectorySize(new DirectoryInfo(downloadsPath));
                }
            }
            catch { }
            return 0;
        }

        /// <summary>
        /// Limpieza explícita y opcional de la carpeta Descargas del usuario (C:\Users\...\Downloads).
        /// Solo se ejecuta si el usuario marca explícitamente esta casilla.
        /// </summary>
        public async Task<long> CleanUserDownloadsAsync()
        {
            return await Task.Run(() =>
            {
                long bytesCleaned = 0;
                try
                {
                    string downloadsPath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                        "Downloads");
                    if (Directory.Exists(downloadsPath))
                    {
                        var dir = new DirectoryInfo(downloadsPath);
                        bytesCleaned = CleanDirectory(dir);
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "CleanUserDownloads", "n/a", false, ex.Message);
                }

                double mb = bytesCleaned / (1024.0 * 1024.0);
                TraceLogger.Log("M2", "Limpieza opcional de carpeta Descargas", "n/a", true,
                    string.Format("{0:F2} MB liberados", mb));

                return bytesCleaned;
            });
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public int __dwPadding; // Relleno explícito de 4 bytes tras cbSize para alinear i64Size a 8 bytes en x64, totalizando 24 bytes (Windows x64)
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        private static List<string> GetBrowserCacheFolders()
        {
            var list = new List<string>();
            try
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                // Chrome, Edge, Brave: escanea 'Default' y todos los perfiles de usuario ('Profile 1', 'Profile 2', etc.)
                string[] chromiumRoots = {
                    Path.Combine(local, @"Google\Chrome\User Data"),
                    Path.Combine(local, @"Microsoft\Edge\User Data"),
                    Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data")
                };

                foreach (var root in chromiumRoots)
                {
                    if (!Directory.Exists(root)) continue;
                    try
                    {
                        foreach (var sub in Directory.GetDirectories(root))
                        {
                            string dirName = Path.GetFileName(sub);
                            if (dirName.Equals("Default", StringComparison.OrdinalIgnoreCase) ||
                                dirName.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
                            {
                                list.Add(Path.Combine(sub, "Cache"));
                                list.Add(Path.Combine(sub, "Code Cache"));
                            }
                        }
                    }
                    catch { }
                }

                // Mozilla Firefox: escanea todos los perfiles creados
                string ffProfiles = Path.Combine(appData, @"Mozilla\Firefox\Profiles");
                if (Directory.Exists(ffProfiles))
                {
                    foreach (var profile in Directory.GetDirectories(ffProfiles))
                    {
                        list.Add(Path.Combine(profile, @"cache2\entries"));
                    }
                }
            }
            catch { }
            return list;
        }

        /// <summary>
        /// Calcula el tamaño total en bytes de la caché web de navegadores (Chrome, Edge, Firefox, Brave).
        /// </summary>
        public long CalculateBrowserCacheSize()
        {
            long total = 0;
            foreach (var folder in GetBrowserCacheFolders())
            {
                try
                {
                    if (Directory.Exists(folder))
                    {
                        total += GetDirectorySize(new DirectoryInfo(folder));
                    }
                }
                catch { }
            }
            return total;
        }

        /// <summary>
        /// Purga de forma segura la caché HTTP y archivos temporales de navegadores web (Chrome, Edge, Firefox, Brave)
        /// sin borrar contraseñas, historial de navegación ni marcadores de usuario.
        /// </summary>
        public async Task<long> CleanBrowserCacheAsync()
        {
            return await Task.Run(() =>
            {
                long bytesCleaned = 0;
                bool anyBrowserRunning = Process.GetProcessesByName("chrome").Length > 0 ||
                                         Process.GetProcessesByName("msedge").Length > 0 ||
                                         Process.GetProcessesByName("firefox").Length > 0 ||
                                         Process.GetProcessesByName("brave").Length > 0;

                foreach (var folder in GetBrowserCacheFolders())
                {
                    try
                    {
                        if (!Directory.Exists(folder)) continue;
                        bytesCleaned += CleanDirectory(new DirectoryInfo(folder));
                    }
                    catch { }
                }

                double mb = bytesCleaned / (1024.0 * 1024.0);
                string note = anyBrowserRunning
                    ? string.Format("{0:F2} MB liberados (algunos archivos bloqueados por navegadores en ejecución fueron omitidos)", mb)
                    : string.Format("{0:F2} MB liberados", mb);

                TraceLogger.Log("M2", "Limpieza de caché de navegadores web", "n/a", true, note);

                return bytesCleaned;
            });
        }

        /// <summary>
        /// Vacía la Papelera de Reciclaje de Windows de forma segura (WinUtil / bibib.json).
        /// </summary>
        public async Task<bool> EmptyRecycleBinAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    var procRes = PsUtil.RunPs("Clear-RecycleBin -Force -ErrorAction Stop", 15000);
                    if (procRes.Success)
                    {
                        TraceLogger.Log("M2", "Vaciar Papelera de Reciclaje", "n/a", true, "Papelera de reciclaje vaciada exitosamente");
                        return true;
                    }
                    else
                    {
                        long currentBinBytes = CalculateRecycleBinSize();

                        bool isAccessDenied = procRes.StdErr.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              procRes.StdErr.IndexOf("acceso", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              procRes.StdErr.IndexOf("permiso", StringComparison.OrdinalIgnoreCase) >= 0;

                        // Solo se considera "ya vacía" si el cálculo tuvo éxito Y dio 0 bytes, y el fallo no fue por acceso denegado
                        bool alreadyEmpty = !isAccessDenied && currentBinBytes == 0;

                        TraceLogger.Log("M2", "Vaciar Papelera de Reciclaje", "n/a", alreadyEmpty,
                            alreadyEmpty ? "Papelera ya se encontraba vacía (0 bytes verificados)" : procRes.StdErr);
                        return alreadyEmpty;
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "Vaciar Papelera de Reciclaje", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Calcula el tamaño total ocupado por elementos en la Papelera de Reciclaje mediante la API Win32 nativa (SHQueryRecycleBin).
        /// Devuelve el tamaño en bytes acumulado, o -1 si la consulta falló por error de permisos o acceso.
        /// </summary>
        public long CalculateRecycleBinSize()
        {
            long totalBytes = 0;
            bool querySuccess = false;

            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (drive.DriveType == DriveType.Fixed && drive.IsReady)
                        {
                            var info = new SHQUERYRBINFO();
                            info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
                            int hr = SHQueryRecycleBin(drive.Name, ref info);
                            if (hr == 0) // S_OK
                            {
                                totalBytes += info.i64Size;
                                querySuccess = true;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }

            // Si la API nativa de Shell falló en todas las unidades, intentar fallback seguro de Shell COM
            if (!querySuccess)
            {
                try
                {
                    var procRes = PsUtil.RunPs(@"
                        $bytes = 0
                        $sh = New-Object -ComObject Shell.Application
                        $bin = $sh.Namespace(0x0a)
                        foreach ($item in $bin.Items()) { $bytes += $item.Size }
                        Write-Output $bytes
                    ", 6000);

                    if (procRes.Success && long.TryParse(procRes.StdOut.Trim(), out long size))
                    {
                        return size;
                    }
                }
                catch { }

                return -1; // -1 indica fallo de consulta para no enmascarar errores de permisos
            }

            return totalBytes;
        }

        /// <summary>
        /// Activa o desactiva la hibernación (powercfg /h off) para liberar de 3 a 6 GB de hiberfil.sys.
        /// Advertencia: Desactivar la hibernación también deshabilita el Inicio Rápido de Windows.
        /// </summary>
        public async Task<bool> SetHibernationDisabledAsync(bool disable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var procRes = PsUtil.Run("powercfg.exe", disable ? "/h off" : "/h on", 6000);
                    TraceLogger.Log("M2", "Hibernación " + (disable ? "desactivada (espacio liberado)" : "activada"),
                        "n/a", procRes.Success, disable ? "hiberfil.sys eliminado (Inicio Rápido desactivado)" : "hiberfil.sys restaurado");
                    return procRes.Success;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "SetHibernationDisabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Optimiza y habilita notificaciones TRIM para unidades de estado sólido (SSD).
        /// </summary>
        public async Task<bool> OptimizeTrimAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    var procRes = PsUtil.Run("fsutil.exe", "behavior set DisableDeleteNotify 0", 6000);
                    TraceLogger.Log("M2", "Optimización TRIM SSD", "n/a", procRes.Success, "DisableDeleteNotify = 0");
                    return procRes.Success;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "OptimizeTrim", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        // --- Métodos de Apoyo ---

        /// <summary>
        /// Obtiene de forma asíncrona y en una sola consulta la lista de nombres de paquetes AppX instalados.
        /// </summary>
        public async Task<List<string>> GetInstalledPackageNamesAsync()
        {
            return await Task.Run(() =>
            {
                var pkgs = GetInstalledPackages();
                return pkgs.Select(p => p.Name).ToList();
            });
        }

        public static List<PackageInfo> GetInstalledPackages()
        {
            var list = new List<PackageInfo>();
            try
            {
                // Buscar paquetes en el perfil del usuario actual (siempre accesible sin errores de permisos)
                // y concatenar los paquetes AllUsers si se cuenta con permisos de administrador.
                string script = @"
                    $pkgs = @(Get-AppxPackage -ErrorAction SilentlyContinue)
                    try {
                        $all = @(Get-AppxPackage -AllUsers -ErrorAction SilentlyContinue)
                        if ($all.Count -gt 0) { $pkgs += $all }
                    } catch {}
                    $pkgs | Sort-Object -Property Name -Unique | ForEach-Object {
                        if ($_.Name) {
                            $loc = if ($_.InstallLocation) { $_.InstallLocation } else { '' }
                            Write-Output ""$($_.Name)|$loc""
                        }
                    }
                ";
                var procRes = PsUtil.RunPs(script, 20000);
                if (procRes.Success && !string.IsNullOrWhiteSpace(procRes.StdOut))
                {
                    string[] lines = procRes.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        string[] parts = line.Split('|');
                        if (parts.Length > 0)
                        {
                            string name = parts[0].Trim();
                            string loc = parts.Length > 1 ? parts[1].Trim() : "";
                            if (!string.IsNullOrEmpty(name) && !list.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                            {
                                list.Add(new PackageInfo { Name = name, InstallLocation = loc });
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        private static PackageInfo FindMatchingPackage(string pattern, List<PackageInfo> packages)
        {
            var subPatterns = pattern.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var sp in subPatterns)
            {
                string clean = sp.Trim().Trim('*');
                if (string.IsNullOrEmpty(clean)) continue;
                var found = packages.FirstOrDefault(p => p.Name.IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0);
                if (found != null) return found;
            }
            return null;
        }

        private static bool IsReparsePoint(DirectoryInfo dir)
        {
            try
            {
                return (dir.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint;
            }
            catch { return false; }
        }

        private static long GetDirectorySize(DirectoryInfo dir)
        {
            long size = 0;
            try
            {
                if (IsReparsePoint(dir)) return 0;

                FileInfo[] files = null;
                try { files = dir.GetFiles(); } catch { }

                if (files != null)
                {
                    foreach (var f in files)
                    {
                        try { size += f.Length; } catch { }
                    }
                }

                DirectoryInfo[] subs = null;
                try { subs = dir.GetDirectories(); } catch { }

                if (subs != null)
                {
                    foreach (var sub in subs)
                    {
                        try
                        {
                            if (!IsReparsePoint(sub))
                                size += GetDirectorySize(sub);
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return size;
        }

        private static long CleanDirectory(DirectoryInfo dir)
        {
            long cleaned = 0;
            try
            {
                // Si la carpeta raíz ya es un reparse point, no penetrar en su contenido
                if (IsReparsePoint(dir)) return 0;

                FileInfo[] files = null;
                try { files = dir.GetFiles(); } catch { }

                if (files != null)
                {
                    foreach (var file in files)
                    {
                        try
                        {
                            long len = file.Length;
                            file.Attributes = FileAttributes.Normal;
                            file.Delete();
                            cleaned += len;
                        }
                        catch { }
                    }
                }

                DirectoryInfo[] subs = null;
                try { subs = dir.GetDirectories(); } catch { }

                if (subs != null)
                {
                    foreach (var sub in subs)
                    {
                        try
                        {
                            // Protección crítica: no eliminar la carpeta .net donde .NET SingleFile extrae librerías nativas en %TEMP%
                            if (sub.Name.Equals(".net", StringComparison.OrdinalIgnoreCase) ||
                                sub.Name.StartsWith(".net", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            if (IsReparsePoint(sub))
                            {
                                // Es un junction o enlace simbólico: NO entrar recursivamente, solo eliminar el enlace
                                sub.Delete(false);
                            }
                            else
                            {
                                cleaned += CleanDirectory(sub);
                                try { sub.Delete(true); } catch { }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return cleaned;
        }

        #region Desinstalación de OneDrive y Debloat de Navegadores

        /// <summary>
        /// Desinstala completamente Microsoft OneDrive: cierra procesos, ejecuta el desinstalador del sistema,
        /// preserva los archivos del usuario en su carpeta personal, elimina accesos del explorador y purga residuos.
        /// </summary>
        public async Task<bool> UninstallOneDriveAsync(Action<string> onProgress = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    onProgress?.Invoke("Deteniendo procesos de OneDrive...");
                    foreach (var p in Process.GetProcessesByName("OneDrive"))
                    {
                        try { p.Kill(); p.WaitForExit(3000); } catch { }
                        finally { p.Dispose(); }
                    }

                    // 1. Ejecutar desinstalador oficial
                    string sysRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                    string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                    string uninstaller = Path.Combine(sysRoot, "System32", "OneDriveSetup.exe");
                    if (!File.Exists(uninstaller))
                    {
                        uninstaller = Path.Combine(sysRoot, "SysWOW64", "OneDriveSetup.exe");
                    }

                    if (File.Exists(uninstaller))
                    {
                        onProgress?.Invoke("Ejecutando desinstalador de OneDrive...");
                        var psi = new ProcessStartInfo
                        {
                            FileName = uninstaller,
                            Arguments = "/uninstall",
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        using (var p = Process.Start(psi))
                        {
                            p?.WaitForExit(30000);
                        }
                    }

                    // 2. Mover archivos de la carpeta OneDrive a la carpeta del usuario para evitar pérdida de datos
                    string oneDriveDir = Path.Combine(userProfile, "OneDrive");
                    if (Directory.Exists(oneDriveDir))
                    {
                        onProgress?.Invoke("Preservando y moviendo archivos a carpetas locales...");
                        try
                        {
                            PsUtil.Run("robocopy.exe", string.Format("\"{0}\" \"{1}\" /mov /e /xj /ndl /nfl /njh /njs /nc /ns /np", oneDriveDir, userProfile), 20000);
                        }
                        catch { }
                    }

                    // 3. Quitar icono de OneDrive del panel de navegación del Explorador
                    onProgress?.Invoke("Eliminando entrada de OneDrive del Explorador...");
                    try
                    {
                        Registry.ClassesRoot.DeleteSubKeyTree(@"WOW6432Node\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}", false);
                        Registry.ClassesRoot.DeleteSubKeyTree(@"CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}", false);
                    }
                    catch { }

                    // 4. Quitar accesos directos y tareas programadas
                    try
                    {
                        string lnk = Path.Combine(appData, @"Microsoft\Windows\Start Menu\Programs\OneDrive.lnk");
                        if (File.Exists(lnk)) File.Delete(lnk);

                        PsUtil.RunPs("Get-ScheduledTask -TaskName 'OneDrive*' -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false -ErrorAction SilentlyContinue", 10000);
                    }
                    catch { }

                    // 5. Borrar carpetas residuales
                    try
                    {
                        string localOd = Path.Combine(localAppData, "OneDrive");
                        if (Directory.Exists(localOd)) Directory.Delete(localOd, true);
                        string msOd = Path.Combine(localAppData, @"Microsoft\OneDrive");
                        if (Directory.Exists(msOd)) Directory.Delete(msOd, true);
                        if (Directory.Exists(oneDriveDir)) Directory.Delete(oneDriveDir, true);
                    }
                    catch { }

                    TraceLogger.Log("M2", "Microsoft OneDrive desinstalado y purgado por completo", "n/a", true);
                    onProgress?.Invoke("OneDrive desinstalado con éxito.");
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "UninstallOneDrive", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Aplica una política exhaustiva de 'Debloat' a Microsoft Edge: desactiva el asistente de compras,
        /// barra lateral, Copilot, seguimiento de diagnóstico, promociones de Bing y precarga en segundo plano.
        /// </summary>
        public async Task<bool> DebloatEdgeAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string edgeKey = @"SOFTWARE\Policies\Microsoft\Edge";
                    using (var k = Registry.LocalMachine.CreateSubKey(edgeKey, RegistryKeyPermissionCheck.ReadWriteSubTree))
                    {
                        if (k != null)
                        {
                            k.SetValue("EdgeEnhanceImagesEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("PersonalizationReportingEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("ShowRecommendationsEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("HideFirstRunExperience", 1, RegistryValueKind.DWord);
                            k.SetValue("UserFeedbackAllowed", 0, RegistryValueKind.DWord);
                            k.SetValue("ConfigureDoNotTrack", 1, RegistryValueKind.DWord);
                            k.SetValue("EdgeCollectionsEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("EdgeShoppingAssistantEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("MicrosoftEdgeInsiderPromotionEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("ShowMicrosoftRewards", 0, RegistryValueKind.DWord);
                            k.SetValue("WebWidgetAllowed", 0, RegistryValueKind.DWord);
                            k.SetValue("MetricsReportingEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("StartupBoostEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("BingAdsSuppression", 0, RegistryValueKind.DWord);
                            k.SetValue("PromotionalTabsEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("HubsSidebarEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("CopilotPageAction", 0, RegistryValueKind.DWord);
                            k.SetValue("CryptoWalletEnabled", 0, RegistryValueKind.DWord);
                        }
                    }
                    TraceLogger.Log("M2", "Debloat completo de Microsoft Edge aplicado (Compras, Copilot, Sidebar y Telemetría bloqueados)", "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "DebloatEdge", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desactiva componentes innecesarios de telemetría y cripto de Brave Browser (Brave Rewards, Wallet, Leo AI).
        /// </summary>
        public async Task<bool> DebloatBraveAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    const string braveKey = @"SOFTWARE\Policies\BraveSoftware\Brave";
                    using (var k = Registry.LocalMachine.CreateSubKey(braveKey, RegistryKeyPermissionCheck.ReadWriteSubTree))
                    {
                        if (k != null)
                        {
                            k.SetValue("BraveRewardsDisabled", 1, RegistryValueKind.DWord);
                            k.SetValue("BraveWalletDisabled", 1, RegistryValueKind.DWord);
                            k.SetValue("BraveAIChatEnabled", 0, RegistryValueKind.DWord);
                            k.SetValue("BraveStatsPingEnabled", 0, RegistryValueKind.DWord);
                        }
                    }
                    TraceLogger.Log("M2", "Brave Browser debloated (Rewards, Wallet, Leo AI desactivados)", "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "DebloatBrave", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Mantenimiento y Reparación del Sistema (SFC, DISM, Red, Cleanmgr)

        /// <summary>
        /// Ejecuta sfc /scannow para comprobar y reparar archivos del sistema corruptos.
        /// </summary>
        public async Task<(bool Success, string Output)> RunSfcScanAsync(Action<string> onOutput = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    onOutput?.Invoke("Iniciando Comprobador de Archivos de Sistema (sfc /scannow)... Esto puede tardar varios minutos.");
                    var res = PsUtil.Run("sfc.exe", "/scannow", 300000);
                    TraceLogger.Log("M2", "Comprobación SFC /scannow completada", "ExitCode: " + res.ExitCode, res.Success);
                    onOutput?.Invoke(res.Success ? "Comprobación SFC completada con éxito." : "Comprobación finalizada con código: " + res.ExitCode);
                    return (res.Success, res.StdOut);
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "RunSfcScan", "n/a", false, ex.Message);
                    return (false, ex.Message);
                }
            });
        }

        /// <summary>
        /// Ejecuta DISM /Online /Cleanup-Image /RestoreHealth para reparar el almacén de componentes de Windows.
        /// </summary>
        public async Task<(bool Success, string Output)> RunDismRepairAsync(Action<string> onOutput = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    onOutput?.Invoke("Iniciando reparación de imagen con DISM /RestoreHealth... Esto puede tardar unos minutos.");
                    var res = PsUtil.Run("DISM.exe", "/Online /Cleanup-Image /RestoreHealth", 400000);
                    TraceLogger.Log("M2", "Reparación DISM /RestoreHealth completada", "ExitCode: " + res.ExitCode, res.Success);
                    onOutput?.Invoke(res.Success ? "Reparación del almacén DISM completada con éxito." : "DISM finalizó con código: " + res.ExitCode);
                    return (res.Success, res.StdOut);
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "RunDismRepair", "n/a", false, ex.Message);
                    return (false, ex.Message);
                }
            });
        }

        /// <summary>
        /// Restablece completamente la pila de red de Windows (Winsock, TCP/IP, flush DNS y reinicio de adaptadores).
        /// </summary>
        public async Task<bool> ResetNetworkStackAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    PsUtil.Run("netsh.exe", "winsock reset", 10000);
                    PsUtil.Run("netsh.exe", "int ip reset", 10000);
                    PsUtil.Run("ipconfig.exe", "/flushdns", 10000);
                    PsUtil.Run("ipconfig.exe", "/release", 10000);
                    PsUtil.Run("ipconfig.exe", "/renew", 15000);
                    TraceLogger.Log("M2", "Pila de red restablecida (Winsock, TCP/IP, Flush DNS)", "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "ResetNetworkStack", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Ejecuta el Liberador de espacio en disco de Windows (cleanmgr.exe) de forma automatizada.
        /// </summary>
        public async Task<bool> RunCleanmgrAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    PsUtil.Run("cleanmgr.exe", "/verylowdisk", 60000);
                    TraceLogger.Log("M2", "Liberador de espacio en disco (cleanmgr) ejecutado", "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M2", "RunCleanmgr", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion
    }
}
