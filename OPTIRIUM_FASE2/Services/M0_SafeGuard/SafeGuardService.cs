using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Models;

namespace OPTIRIUM_FASE2.Services.M0_SafeGuard
{
    public class RestorePointResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int ExitCode { get; set; }
        public string StandardOutput { get; set; } = string.Empty;
        public string StandardError { get; set; } = string.Empty;
    }

    public class SystemIntegrityResult
    {
        public bool IsHealthy { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string RawOutput { get; set; } = string.Empty;
    }

    /// <summary>
    /// Módulo M0 - SafeGuard Core.
    /// Garantiza la seguridad previa, verificación de privilegios de Administrador (UAC),
    /// creación de puntos de restauración vía VSS y auditoría de integridad.
    /// </summary>
    public class SafeGuardService
    {
        private const string SystemRestoreKey =
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";

        private object _prevFrequency;
        private bool _frequencyChanged;

        /// <summary>
        /// Verifica si la aplicación se ejecuta con privilegios de Administrador (UAC).
        /// </summary>
        public bool IsAdministrator()
        {
            try
            {
                using (var identity = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reinicia la aplicación solicitando elevación de permisos mediante UAC.
        /// </summary>
        public void RestartAsAdministrator()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    UseShellExecute = true,
                    WorkingDirectory = Environment.CurrentDirectory,
                    FileName = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName,
                    Verb = "runas"
                };
                Process.Start(psi);
                Application.Current?.Shutdown();
            }
            catch (Exception ex)
            {
                TraceLogger.Log("M0", "Elevación UAC cancelada por el usuario", "n/a", false, ex.Message);
            }
        }

        /// <summary>
        /// Bypasea el límite de frecuencia de 24 horas de Windows que ignora Checkpoint-Computer
        /// si ya se creó un punto recientemente.
        /// </summary>
        private void BypassRestorePointFrequencyLimit()
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = baseKey.CreateSubKey(SystemRestoreKey, true))
                {
                    if (key != null)
                    {
                        _prevFrequency = key.GetValue("SystemRestorePointCreationFrequency");
                        string prev = _prevFrequency != null ? _prevFrequency.ToString() : "(no definido)";
                        key.SetValue("SystemRestorePointCreationFrequency", 0, RegistryValueKind.DWord);
                        _frequencyChanged = true;
                        TraceLogger.Log("M0", "Bypass límite 24h: SystemRestorePointCreationFrequency=0", prev, true);
                    }
                }
            }
            catch (Exception ex)
            {
                TraceLogger.Log("M0", "Bypass límite 24h", "n/a", false, ex.Message);
            }
        }

        /// <summary>
        /// Restaura el límite de frecuencia de puntos de restauración.
        /// </summary>
        private void RestoreFrequencyLimit()
        {
            if (!_frequencyChanged) return;
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = baseKey.CreateSubKey(SystemRestoreKey, true))
                {
                    if (key != null)
                    {
                        if (_prevFrequency == null)
                            key.DeleteValue("SystemRestorePointCreationFrequency", false);
                        else
                            key.SetValue("SystemRestorePointCreationFrequency", _prevFrequency, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
            _frequencyChanged = false;
        }

        /// <summary>
        /// Crea asíncronamente un punto de restauración del sistema mediante PowerShell y VSS.
        /// </summary>
        public async Task<RestorePointResult> CreateRestorePointAsync(
            string description = "OPTIRIUM_SafeGuard_Punto_Restauracion",
            IProgress<int> progress = null)
        {
            var result = new RestorePointResult();

            if (!IsAdministrator())
            {
                result.Success = false;
                result.Message = "Se requieren privilegios de Administrador para crear un punto de restauración.";
                result.ExitCode = -1;
                TraceLogger.Log("M0", "Crear punto restauración: " + description, "n/a", false,
                    "Sin privilegios de Administrador");
                return result;
            }

            progress?.Report(15);
            BypassRestorePointFrequencyLimit();
            string safeDescription = description.Replace("'", "''");

            return await Task.Run(() =>
            {
                try
                {
                    progress?.Report(25);

                    // Ultimo punto conocido ANTES de crear. La verificacion se hace SIEMPRE contra el catalogo de Windows,
                    // nunca solo por el codigo de salida (Checkpoint-Computer puede terminar sin error y sin crear nada).
                    int prevSeq = GetLatestRestoreSequence();

                    // Paso 1 (rapido): servicios VSS activos y proteccion habilitada en la unidad del sistema.
                    // No se toca el espacio reservado de sombra: reducirlo podria borrar puntos antiguos del usuario.
                    string preflight = @"
$ErrorActionPreference = 'SilentlyContinue'
try { Start-Service -Name vss } catch { }
try { Start-Service -Name swprv } catch { }
$d = $env:SystemDrive
if (-not $d) { $d = 'C:' }
try { Enable-ComputerRestore -Drive ($d + '\') } catch { }
exit 0
";
                    PsUtil.RunPs(preflight, 90000);
                    progress?.Report(40);

                    // Paso 2 (lento en discos HDD): crear el punto. Un solo intento; reintentar duplicaria la espera.
                    string script = string.Format(@"
$ErrorActionPreference = 'Stop'
try {{
    Checkpoint-Computer -Description '{0}' -RestorePointType 'MODIFY_SETTINGS'
}} catch {{
    Write-Error $_.Exception.Message
    exit 1
}}
exit 0
", safeDescription);

                    progress?.Report(50);
                    // Hasta 10 minutos: en HDD con alta carga de E/S la instantanea VSS puede tardar mucho.
                    var procRes = PsUtil.RunPs(script, CreatePointTimeoutMs);
                    bool timedOut = procRes.TimedOut;

                    int curSeq = GetLatestRestoreSequence();
                    bool verified = curSeq >= 0 && prevSeq >= 0 && curSeq > prevSeq;

                    // Si se agoto el tiempo, matar PowerShell NO cancela a VSS: sigue trabajando en segundo plano.
                    // Se espera un margen adicional consultando el catalogo antes de dar el punto por fallido.
                    if (!verified && (timedOut || procRes.Success))
                    {
                        int graceMs = timedOut ? 240000 : 30000;
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        while (sw.ElapsedMilliseconds < graceMs)
                        {
                            System.Threading.Thread.Sleep(8000);
                            curSeq = GetLatestRestoreSequence();
                            if (curSeq >= 0 && prevSeq >= 0 && curSeq > prevSeq) { verified = true; break; }
                        }
                    }

                    bool cannotVerify = (prevSeq < 0 || curSeq < 0);
                    result.StandardOutput = procRes.StdOut;
                    result.StandardError = procRes.StdErr;
                    result.ExitCode = procRes.ExitCode;
                    result.Success = verified || (procRes.Success && cannotVerify);

                    if (verified)
                        result.Message = "Punto de restauración creado y verificado en el catálogo de Windows.";
                    else if (result.Success)
                        result.Message = "Punto de restauración creado (Windows no permitió verificarlo en el catálogo).";
                    else if (timedOut)
                        result.Message = "Windows no terminó de crear el punto de restauración (se esperó más de 10 minutos). " +
                                         "Cierra otros programas, espera a que el disco se calme e inténtalo de nuevo.";
                    else if (procRes.Success)
                        result.Message = "Windows no registró un punto de restauración nuevo. Revisa que la protección del sistema " +
                                         "no esté desactivada por directiva y que haya espacio libre en la unidad del sistema.";
                    else
                        result.Message = !string.IsNullOrWhiteSpace(procRes.StdErr)
                            ? string.Format("Error ({0}): {1}", procRes.ExitCode, procRes.StdErr)
                            : "No se pudo crear el punto de restauración.";

                    TraceLogger.Log("M0", "Crear punto restauración: " + description,
                        "n/a", result.Success,
                        result.Success ? result.Message : result.StandardError);
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ExitCode = -99;
                    result.Message = "Excepción al ejecutar la restauración: " + ex.Message;
                    result.StandardError = ex.ToString();
                    TraceLogger.Log("M0", "Crear punto restauración: " + description, "n/a", false, ex.Message);
                }
                finally
                {
                    RestoreFrequencyLimit();
                    progress?.Report(100);
                }

                return result;
            });
        }

        private const int CreatePointTimeoutMs = 600000; // 10 min (HDD lentos)

        /// <summary>
        /// Ultimo SequenceNumber del catalogo de puntos de Windows. 0 = no hay puntos; -1 = no se pudo consultar.
        /// </summary>
        private static int GetLatestRestoreSequence()
        {
            try
            {
                var r = PsUtil.RunPs("$p = Get-ComputerRestorePoint -ErrorAction SilentlyContinue | Sort-Object SequenceNumber -Descending | Select-Object -First 1; if ($p) { [int]$p.SequenceNumber } else { 0 }", 45000);
                if (r.TimedOut || r.ExitCode != 0) return -1;
                string[] lines = (r.StdOut ?? "").Split('\n');
                for (int i = lines.Length - 1; i >= 0; i--)
                {
                    int n;
                    if (int.TryParse(lines[i].Trim(), out n)) return n;
                }
                return -1;
            }
            catch { return -1; }
        }

        /// <summary>
        /// Obtiene la lista de puntos de restauración reales del sistema operativo.
        /// </summary>
        public async Task<List<RestorePoint>> GetExistingRestorePointsAsync()
        {
            return await Task.Run(() =>
            {
                var list = new List<RestorePoint>();
                try
                {
                    string script = @"
                        Get-ComputerRestorePoint -ErrorAction SilentlyContinue |
                        Select-Object SequenceNumber, Description, CreationTime |
                        ForEach-Object {
                            $t = [Management.ManagementDateTimeConverter]::ToDateTime($_.CreationTime).ToString('o')
                            ""$($_.SequenceNumber)|$($_.Description)|$t""
                        }
                    ";

                    var procRes = PsUtil.RunPs(script, 15000);
                    if (procRes.Success && !string.IsNullOrWhiteSpace(procRes.StdOut))
                    {
                        string[] lines = procRes.StdOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var line in lines)
                        {
                            string[] parts = line.Split('|');
                            if (parts.Length >= 2)
                            {
                                long seq = 0;
                                long.TryParse(parts[0], out seq);
                                string desc = parts[1];
                                DateTime dt = DateTime.Now;
                                if (parts.Length >= 3)
                                {
                                    DateTime.TryParse(parts[2], out dt);
                                }

                                list.Add(new RestorePoint
                                {
                                    Name = desc,
                                    Note = "Punto del Sistema #" + seq,
                                    Created = dt,
                                    IsNew = false
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    TraceLogger.Log("M0", "Consultar puntos existentes", "n/a", false, ex.Message);
                }

                return list;
            });
        }

        /// <summary>
        /// Ejecuta el Comprobador de recursos de Windows (sfc.exe /verifyonly) para auditar
        /// la integridad de los archivos del sistema sin alterar nada.
        /// </summary>
        public async Task<SystemIntegrityResult> VerifySystemIntegrityAsync(IProgress<int> progress = null)
        {
            return await Task.Run(() =>
            {
                var res = new SystemIntegrityResult();
                try
                {
                    progress?.Report(20);
                    // Timeout ampliado a 4 minutos (240.000 ms) con codificación Unicode para capturar stdout de sfc.exe
                    var procRes = PsUtil.Run("sfc.exe", "/verifyonly", 240000, System.Text.Encoding.Unicode);
                    progress?.Report(100);

                    res.RawOutput = procRes.StdOut;

                    if (procRes.TimedOut)
                    {
                        res.IsHealthy = false;
                        res.Summary = "Tiempo de espera agotado al auditar archivos del sistema con SFC (> 4 minutos). Ejecute una comprobación manual desde la terminal si su disco es mecánico.";
                        TraceLogger.Log("M0", "Auditoría SFC", "n/a", false, "Timeout agotado al ejecutar sfc /verifyonly");
                        return res;
                    }

                    // Limpiar caracteres nulos residuales y normalizar
                    string outText = (procRes.StdOut ?? "").Replace("\0", "").ToLowerInvariant();

                    bool hasViolations = procRes.ExitCode != 0 ||
                                         outText.Contains("encontró archivos dañados") ||
                                         outText.Contains("found corrupt files") ||
                                         outText.Contains("encontró infracciones") ||
                                         outText.Contains("integrity violations");

                    bool isExplicitlyClean = procRes.ExitCode == 0 &&
                                             (outText.Contains("no encontró ninguna infracción") ||
                                              outText.Contains("did not find any integrity violations") ||
                                              outText.Contains("protección de recursos de windows no encontró") ||
                                              outText.Contains("windows resource protection did not find"));

                    if (isExplicitlyClean)
                    {
                        res.IsHealthy = true;
                        res.Summary = "Comprobación SFC: Todos los archivos protegidos del sistema se encuentran íntegros y validados sin infracciones.";
                        TraceLogger.Log("M0", "Auditoría SFC", "n/a", true, res.Summary);
                    }
                    else if (hasViolations)
                    {
                        res.IsHealthy = false;
                        res.Summary = "Comprobación SFC: Se detectaron infracciones o archivos modificados en el sistema operativo. Se recomienda ejecutar 'sfc /scannow' desde el símbolo del sistema como Administrador para repararlos.";
                        TraceLogger.Log("M0", "Auditoría SFC", "n/a", false, "Infracciones de integridad detectadas por SFC");
                    }
                    else
                    {
                        // Código 0 pero salida no concluyente
                        res.IsHealthy = procRes.Success;
                        res.Summary = procRes.Success
                            ? "Comprobación SFC: Verificación finalizada con código de salida correcto."
                            : "Comprobación SFC: No se pudo completar la verificación de archivos protegidos.";
                        TraceLogger.Log("M0", "Auditoría SFC", "n/a", res.IsHealthy, res.Summary);
                    }
                }
                catch (Exception ex)
                {
                    res.IsHealthy = false;
                    res.Summary = "Error durante el escaneo de integridad: " + ex.Message;
                    TraceLogger.Log("M0", "Auditoría SFC", "n/a", false, ex.Message);
                }
                return res;
            });
        }

        /// <summary>
        /// Ejecuta la comprobación del almacén de componentes DISM (dism.exe /Online /Cleanup-Image /CheckHealth) (WinUtil dism).
        /// </summary>
        public async Task<SystemIntegrityResult> RunDismIntegrityCheckAsync(IProgress<int> progress = null)
        {
            return await Task.Run(() =>
            {
                var res = new SystemIntegrityResult();
                try
                {
                    progress?.Report(25);
                    // Timeout de 2 minutos (120.000 ms)
                    var procRes = PsUtil.Run("dism.exe", "/Online /Cleanup-Image /CheckHealth", 120000);
                    progress?.Report(100);

                    res.RawOutput = procRes.StdOut;

                    if (procRes.TimedOut)
                    {
                        res.IsHealthy = false;
                        res.Summary = "Tiempo de espera agotado al consultar el almacén de componentes con DISM (> 2 minutos).";
                        TraceLogger.Log("M0", "Auditoría DISM", "n/a", false, "Timeout agotado");
                        return res;
                    }

                    string outText = (procRes.StdOut ?? "").ToLowerInvariant();

                    // Detectar si está explícitamente sano primero para evitar colisión de subcadenas ("no se detectaron daños" contiene "se detectaron daños")
                    bool isExplicitlyHealthy = procRes.ExitCode == 0 &&
                                               (outText.Contains("no se detectaron daños") ||
                                                outText.Contains("no se detectaron danos") ||
                                                outText.Contains("no component store corruption detected") ||
                                                outText.Contains("operación se completó correctamente") ||
                                                outText.Contains("operacion se completo correctamente") ||
                                                outText.Contains("operation completed successfully"));

                    // Detectar daños solo si no se declaró explícitamente sano
                    bool hasDamage = procRes.ExitCode != 0 ||
                                     (!isExplicitlyHealthy && (outText.Contains("se detectaron daños") ||
                                                              outText.Contains("se detectaron danos") ||
                                                              outText.Contains("component store is corrupt") ||
                                                              outText.Contains("reparable") ||
                                                              outText.Contains("repairable")));

                    if (isExplicitlyHealthy && !hasDamage)
                    {
                        res.IsHealthy = true;
                        res.Summary = "Comprobación DISM: El almacén de componentes de Windows está íntegro y sin daños detectados.";
                        TraceLogger.Log("M0", "Auditoría DISM CheckHealth", "n/a", true, res.Summary);
                    }
                    else if (hasDamage)
                    {
                        res.IsHealthy = false;
                        res.Summary = "Comprobación DISM: Se detectaron daños en el almacén de componentes de Windows. Se sugiere ejecutar 'DISM /Online /Cleanup-Image /RestoreHealth'.";
                        TraceLogger.Log("M0", "Auditoría DISM CheckHealth", "n/a", false, "Daños detectados en almacén de componentes");
                    }
                    else
                    {
                        res.IsHealthy = procRes.Success;
                        res.Summary = procRes.Success
                            ? "Comprobación DISM: Análisis finalizado con éxito."
                            : "Comprobación DISM: Error al consultar el almacén de componentes (Código " + procRes.ExitCode + ").";
                        TraceLogger.Log("M0", "Auditoría DISM CheckHealth", "n/a", res.IsHealthy, res.Summary);
                    }
                }
                catch (Exception ex)
                {
                    res.IsHealthy = false;
                    res.Summary = "Error durante el análisis DISM: " + ex.Message;
                    TraceLogger.Log("M0", "Auditoría DISM CheckHealth", "n/a", false, ex.Message);
                }
                return res;
            });
        }
    }
}
