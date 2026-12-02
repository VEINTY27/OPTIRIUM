using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.Services.M5_SystemCustomization
{
    public class SystemCustomizationStatus
    {
        public bool IsClassicContextMenuEnabled { get; set; }
        public bool IsTaskbarEndTaskEnabled { get; set; }
        public bool IsTakeOwnershipEnabled { get; set; }
        public bool IsRecommendedSectionHidden { get; set; }
        public bool IsTaskbarLeftAligned { get; set; }
        public bool IsTaskbarButtonsUngrouped { get; set; }
        public bool IsExplorerOpenThisPc { get; set; }
        public bool IsHomeAndGalleryHidden { get; set; }
        public bool IsFileExtensionsVisible { get; set; }
        public bool IsHiddenFilesVisible { get; set; }
        public bool IsCompactViewEnabled { get; set; }
        public bool IsLongPathsEnabled { get; set; }
        public bool IsShortcutSuffixRemoved { get; set; }
        public bool IsDetailedBsodEnabled { get; set; }
        public bool IsVerboseLogonEnabled { get; set; }
        public bool IsUtcHwClockEnabled { get; set; }
    }

    /// <summary>
    /// Módulo M5 - Personalización y Ergonomía de Windows 11.
    /// Restaura la productividad del menú contextual de Windows 10, botón 'Finalizar tarea',
    /// limpia la sección Recomendados del Menú Inicio, abre el Explorador en 'Este equipo',
    /// muestra extensiones y rutas largas, e incorpora herramientas directas en el clic derecho.
    /// </summary>
    public class SystemCustomizationService
    {
        private const string ExplorerAdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        private const string ExplorerPoliciesKey = @"SOFTWARE\Policies\Microsoft\Windows\Explorer";
        private const string FileSystemKey = @"SYSTEM\CurrentControlSet\Control\FileSystem";
        private const string CrashControlKey = @"SYSTEM\CurrentControlSet\Control\CrashControl";
        private const string PoliciesSystemKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
        private const string TimeZoneKey = @"SYSTEM\CurrentControlSet\Control\TimeZoneInformation";
        private const string NamingTemplatesKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\NamingTemplates";
        private const string ClassicContextClsid = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32";

        public async Task<SystemCustomizationStatus> GetStatusAsync()
        {
            return await Task.Run(() =>
            {
                var s = new SystemCustomizationStatus();

                // 1. Menú contextual clásico de Windows 10
                s.IsClassicContextMenuEnabled = CheckRegistryKeyExists(Registry.CurrentUser, ClassicContextClsid);

                // 2. Finalizar Tarea en barra de tareas
                s.IsTaskbarEndTaskEnabled = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarEndTask", 1);

                // 3. Take Ownership
                s.IsTakeOwnershipEnabled = CheckRegistryKeyExists(Registry.ClassesRoot, @"*\shell\runas");

                // 4. Ocultar Recomendados en Menú Inicio
                s.IsRecommendedSectionHidden = CheckRegistryDword(Registry.CurrentUser, ExplorerPoliciesKey, "HideRecommendedSection", 1) ||
                                               CheckRegistryDword(Registry.LocalMachine, ExplorerPoliciesKey, "HideRecommendedSection", 1);

                // 5. Alineación de barra de tareas (0 = izquierda)
                s.IsTaskbarLeftAligned = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarAl", 0);

                // 6. Desagrupar botones de barra de tareas (TaskbarGlomLevel: 1 o 2)
                s.IsTaskbarButtonsUngrouped = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarGlomLevel", 1) ||
                                              CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarGlomLevel", 2);

                // 7. Abrir Explorador en 'Este equipo' (LaunchTo = 1)
                s.IsExplorerOpenThisPc = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "LaunchTo", 1);

                // 8. Ocultar Home / Galería
                s.IsHomeAndGalleryHidden = CheckRegistryDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree", 0);

                // 9. Mostrar extensiones de archivo (HideFileExt = 0)
                s.IsFileExtensionsVisible = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "HideFileExt", 0);

                // 10. Mostrar archivos ocultos (Hidden = 1)
                s.IsHiddenFilesVisible = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "Hidden", 1);

                // 11. Vista compacta
                s.IsCompactViewEnabled = CheckRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "UseCompactMode", 1);

                // 12. Rutas largas
                s.IsLongPathsEnabled = CheckRegistryDword(Registry.LocalMachine, FileSystemKey, "LongPathsEnabled", 1);

                // 13. Sufijo - Acceso directo
                s.IsShortcutSuffixRemoved = CheckRegistryString(Registry.CurrentUser, NamingTemplatesKey, "ShortcutNameTemplate", "%s.lnk");

                // 14. BSOD detallado
                s.IsDetailedBsodEnabled = CheckRegistryDword(Registry.LocalMachine, CrashControlKey, "DisplayParameters", 1);

                // 15. Verbose Logon
                s.IsVerboseLogonEnabled = CheckRegistryDword(Registry.LocalMachine, PoliciesSystemKey, "VerboseStatus", 1);

                // 16. Reloj UTC
                s.IsUtcHwClockEnabled = CheckRegistryDword(Registry.LocalMachine, TimeZoneKey, "RealTimeIsUniversal", 1);

                return s;
            });
        }

        #region Menú Contextual y Barra de Tareas

        /// <summary>
        /// Activa o desactiva el menú contextual clásico completo de Windows 10 (sin el botón 'Mostrar más opciones').
        /// </summary>
        public async Task<bool> SetClassicContextMenuEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (enable)
                    {
                        using (var k = Registry.CurrentUser.CreateSubKey(ClassicContextClsid))
                        {
                            if (k != null)
                            {
                                k.SetValue("", ""); // Valor por defecto vacío activa el InprocServer clásico
                                ok = true;
                            }
                            else ok = false;
                        }
                        TraceLogger.Log("M5", "Menú contextual clásico de Windows 10 habilitado", "CLSID activado", ok);
                    }
                    else
                    {
                        try
                        {
                            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}", false);
                        }
                        catch { }
                        ok = true;
                        TraceLogger.Log("M5", "Menú contextual restaurado al predeterminado de Windows 11", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetClassicContextMenuEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Habilita el botón directo 'Finalizar tarea' al hacer clic derecho en cualquier app abierta en la barra de tareas.
        /// </summary>
        public async Task<bool> SetTaskbarEndTaskEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool ok = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarEndTask", val);
                    TraceLogger.Log("M5", "Opción 'Finalizar tarea' en barra de tareas " + (enable ? "habilitada" : "deshabilitada"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetTaskbarEndTaskEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Agrega o quita la opción 'Tomar posesión' (Take Ownership) al menú contextual del clic derecho para archivos y carpetas.
        /// </summary>
        public async Task<bool> SetTakeOwnershipEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (enable)
                    {
                        // Para archivos (*)
                        using (var k = Registry.ClassesRoot.CreateSubKey(@"*\shell\runas"))
                        {
                            k.SetValue("", "Tomar posesión");
                            k.SetValue("NoWorkingDirectory", "");
                            k.SetValue("Position", "middle");
                        }
                        using (var cmd = Registry.ClassesRoot.CreateSubKey(@"*\shell\runas\command"))
                        {
                            cmd.SetValue("", "cmd.exe /c takeown /f \"%1\" && icacls \"%1\" /grant administrators:F");
                            cmd.SetValue("IsolatedCommand", "cmd.exe /c takeown /f \"%1\" && icacls \"%1\" /grant administrators:F");
                        }

                        // Para directorios (Directory)
                        using (var k = Registry.ClassesRoot.CreateSubKey(@"Directory\shell\runas"))
                        {
                            k.SetValue("", "Tomar posesión");
                            k.SetValue("NoWorkingDirectory", "");
                            k.SetValue("Position", "middle");
                        }
                        using (var cmd = Registry.ClassesRoot.CreateSubKey(@"Directory\shell\runas\command"))
                        {
                            cmd.SetValue("", "cmd.exe /c takeown /f \"%1\" /r /d y && icacls \"%1\" /grant administrators:F /t");
                            cmd.SetValue("IsolatedCommand", "cmd.exe /c takeown /f \"%1\" /r /d y && icacls \"%1\" /grant administrators:F /t");
                        }
                        TraceLogger.Log("M5", "Opción 'Tomar posesión' (Take Ownership) añadida al menú contextual", "n/a", true);
                    }
                    else
                    {
                        try { Registry.ClassesRoot.DeleteSubKeyTree(@"*\shell\runas", false); } catch { }
                        try { Registry.ClassesRoot.DeleteSubKeyTree(@"Directory\shell\runas", false); } catch { }
                        TraceLogger.Log("M5", "Opción 'Tomar posesión' removida del menú contextual", "n/a", true);
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetTakeOwnershipEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Cambia la alineación de los iconos de la barra de tareas (Izquierda / Centro).
        /// </summary>
        public async Task<bool> SetTaskbarAlignmentLeftAsync(bool leftAligned)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = leftAligned ? 0 : 1;
                    bool ok = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarAl", val);
                    TraceLogger.Log("M5", "Alineación de barra de tareas: " + (leftAligned ? "Izquierda (Clásico)" : "Centro"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetTaskbarAlignmentLeft", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Desagrupa los botones de la barra de tareas y muestra las etiquetas de las ventanas.
        /// </summary>
        public async Task<bool> SetTaskbarButtonsUngroupedAsync(bool ungroup)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 0 = Siempre agrupar, 1 = Cuando esté llena, 2 = Nunca agrupar
                    int val = ungroup ? 2 : 0;
                    bool b1 = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "TaskbarGlomLevel", val);
                    bool b2 = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "MMTaskbarGlomLevel", val);
                    bool ok = b1 || b2;
                    TraceLogger.Log("M5", "Etiquetas de botones de barra de tareas: " + (ungroup ? "Nunca agrupar / Mostrar etiquetas" : "Agrupar siempre"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetTaskbarButtonsUngrouped", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Menú Inicio de Windows 11

        /// <summary>
        /// Oculta completamente la sección 'Recomendados' en el menú Inicio de Windows 11.
        /// </summary>
        public async Task<bool> SetRecommendedSectionHiddenAsync(bool hide)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = hide ? 1 : 0;
                    bool b1 = SetRegistryDword(Registry.CurrentUser, ExplorerPoliciesKey, "HideRecommendedSection", val);
                    bool b2 = SetRegistryDword(Registry.LocalMachine, ExplorerPoliciesKey, "HideRecommendedSection", val);
                    bool b3 = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "Start_TrackDocs", hide ? 0 : 1);
                    bool ok = b1 || b2;
                    TraceLogger.Log("M5", "Sección 'Recomendados' en Menú Inicio " + (hide ? "ocultada" : "visible"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetRecommendedSectionHidden", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Explorador de Archivos y Sistema de Archivos

        /// <summary>
        /// Configura el Explorador de archivos para que se abra directamente en 'Este equipo' en lugar de 'Inicio'.
        /// </summary>
        public async Task<bool> SetExplorerOpenThisPcAsync(bool thisPc)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 1 = Este equipo, 2 = Inicio / Acceso rápido
                    int val = thisPc ? 1 : 2;
                    bool ok = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "LaunchTo", val);
                    TraceLogger.Log("M5", "Explorador de archivos configurado para abrir en: " + (thisPc ? "Este equipo (This PC)" : "Inicio"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetExplorerOpenThisPc", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Oculta 'Inicio' (Home) y 'Galería' (Gallery) del panel de navegación lateral del Explorador.
        /// </summary>
        public async Task<bool> SetHomeAndGalleryHiddenAsync(bool hide)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = hide ? 0 : 1;
                    const string galleryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}";
                    const string homeKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}";

                    bool b1 = SetRegistryDword(Registry.LocalMachine, galleryKey, "System.IsPinnedToNameSpaceTree", val);
                    bool b2 = SetRegistryDword(Registry.LocalMachine, homeKey, "System.IsPinnedToNameSpaceTree", val);
                    bool ok = b1 || b2;
                    TraceLogger.Log("M5", "Acceso a 'Galería' e 'Inicio' en panel lateral " + (hide ? "ocultado" : "mostrado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetHomeAndGalleryHidden", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Muestra u oculta las extensiones de archivos conocidos (.exe, .txt, .zip, etc.).
        /// </summary>
        public async Task<bool> SetFileExtensionsVisibleAsync(bool visible)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = visible ? 0 : 1; // 0 = Mostrar, 1 = Ocultar
                    bool ok = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "HideFileExt", val);
                    TraceLogger.Log("M5", "Extensiones de archivos " + (visible ? "visibles (HideFileExt=0)" : "ocultas"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetFileExtensionsVisible", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Muestra u oculta los archivos y carpetas ocultos.
        /// </summary>
        public async Task<bool> SetHiddenFilesVisibleAsync(bool visible)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = visible ? 1 : 2; // 1 = Mostrar, 2 = No mostrar
                    bool ok = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "Hidden", val);
                    TraceLogger.Log("M5", "Archivos y carpetas ocultos " + (visible ? "visibles" : "no visibles"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetHiddenFilesVisible", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Activa la vista compacta de carpetas en Windows 11 (reduce el espaciado vertical excesivo entre elementos).
        /// </summary>
        public async Task<bool> SetCompactViewEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool ok = SetRegistryDword(Registry.CurrentUser, ExplorerAdvancedKey, "UseCompactMode", val);
                    TraceLogger.Log("M5", "Vista compacta del Explorador de archivos " + (enable ? "activada" : "desactivada"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetCompactViewEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Habilita soporte para rutas largas de archivos (>260 caracteres - LongPathsEnabled).
        /// </summary>
        public async Task<bool> SetLongPathsEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool ok = SetRegistryDword(Registry.LocalMachine, FileSystemKey, "LongPathsEnabled", val);
                    TraceLogger.Log("M5", "Soporte de rutas largas de archivos (>260 caracteres) " + (enable ? "habilitado" : "deshabilitado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetLongPathsEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Quita el sufijo '- Acceso directo' al crear nuevos enlaces.
        /// </summary>
        public async Task<bool> SetShortcutSuffixRemovedAsync(bool remove)
        {
            return await Task.Run(() =>
            {
                try
                {
                    bool ok;
                    if (remove)
                    {
                        ok = SetRegistryString(Registry.CurrentUser, NamingTemplatesKey, "ShortcutNameTemplate", "%s.lnk");
                        TraceLogger.Log("M5", "Sufijo '- Acceso directo' eliminado para nuevos enlaces", "n/a", ok);
                    }
                    else
                    {
                        ok = DeleteRegistryValue(Registry.CurrentUser, NamingTemplatesKey, "ShortcutNameTemplate");
                        TraceLogger.Log("M5", "Sufijo '- Acceso directo' restaurado a fábrica", "n/a", ok);
                    }
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetShortcutSuffixRemoved", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Diagnóstico de Sistema, BSOD y Reloj UTC

        /// <summary>
        /// Habilita la pantalla azul de la muerte (BSOD) detallada con información de depuración legible.
        /// </summary>
        public async Task<bool> SetDetailedBsodEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool ok = SetRegistryDword(Registry.LocalMachine, CrashControlKey, "DisplayParameters", val);
                    TraceLogger.Log("M5", "Pantalla BSOD detallada con códigos de diagnóstico " + (enable ? "habilitada" : "deshabilitada"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetDetailedBsodEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Muestra mensajes detallados de servicios y controladores durante el inicio y apagado de sesión (Verbose Logon).
        /// </summary>
        public async Task<bool> SetVerboseLogonEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool ok = SetRegistryDword(Registry.LocalMachine, PoliciesSystemKey, "VerboseStatus", val);
                    TraceLogger.Log("M5", "Mensajes detallados de inicio de sesión (Verbose Logon) " + (enable ? "habilitados" : "deshabilitados"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetVerboseLogonEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Configura el reloj de hardware (RTC) en formato UTC (evita desfase de hora en equipos con Dual-Boot Windows + Linux).
        /// </summary>
        public async Task<bool> SetUtcHwClockEnabledAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    int val = enable ? 1 : 0;
                    bool ok = SetRegistryDword(Registry.LocalMachine, TimeZoneKey, "RealTimeIsUniversal", val);
                    TraceLogger.Log("M5", "Reloj de hardware fijado a estándar UTC (Dual-Boot Linux compatible) " + (enable ? "habilitado" : "deshabilitado"), "n/a", ok);
                    return ok;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "SetUtcHwClockEnabled", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        /// <summary>
        /// Reinicia explorer.exe para aplicar los cambios de personalización visual en caliente.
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

                    var procs = Process.GetProcessesByName("explorer");
                    bool running = procs.Length > 0;
                    foreach (var p in procs) p.Dispose();

                    if (!running)
                    {
                        Process.Start(new ProcessStartInfo { FileName = "explorer.exe", UseShellExecute = true });
                    }
                    TraceLogger.Log("M5", "Explorador de Windows (explorer.exe) reiniciado con éxito", "n/a", true);
                    return true;
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M5", "RestartExplorer", "n/a", false, ex.Message);
                    return false;
                }
            });
        }

        #endregion

        #region Helpers de Registro

        private static bool SetRegistryDword(RegistryKey root, string keyPath, string valueName, int value)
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

        private static bool SetRegistryString(RegistryKey root, string keyPath, string valueName, string value)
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

        private static bool DeleteRegistryValue(RegistryKey root, string keyPath, string valueName)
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

        private static bool CheckRegistryKeyExists(RegistryKey root, string keyPath)
        {
            try
            {
                using (var k = root.OpenSubKey(keyPath, false))
                {
                    return k != null;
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

        #endregion
    }
}
