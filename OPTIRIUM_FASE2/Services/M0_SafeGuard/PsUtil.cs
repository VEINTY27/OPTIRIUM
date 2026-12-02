using System;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace OPTIRIUM_FASE2.Services.M0_SafeGuard
{
    public class ProcessResult
    {
        public int ExitCode { get; set; }
        public string StdOut { get; set; } = string.Empty;
        public string StdErr { get; set; } = string.Empty;
        public bool TimedOut { get; set; }
        public bool Success => !TimedOut && ExitCode == 0;
    }

    /// <summary>
    /// Ejecución segura de procesos y scripts PowerShell sin riesgo de deadlocks
    /// por búferes de salida redirigida ni bloqueos indefinidos (con timeout y terminación limpia).
    /// </summary>
    public static class PsUtil
    {
        public static string Args(string script)
        {
            // Forzar codificación UTF-8 en PowerShell para capturar acentos, tildes y caracteres en español sin corrupción OEM
            string fullScript = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; " +
                                "$OutputEncoding = [System.Text.Encoding]::UTF8; " + script;
            return "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " +
                   Convert.ToBase64String(Encoding.Unicode.GetBytes(fullScript));
        }

        public static ProcessResult Run(string fileName, string args, int timeoutMs = 30000, Encoding encoding = null)
        {
            var res = new ProcessResult();
            try
            {
                // sfc.exe de Windows escribe en pipes usando UTF-16 (Unicode); PowerShell usa UTF-8 forzado; herramientas del sistema usan OEM
                Encoding defaultConsoleEnc;
                try
                {
                    defaultConsoleEnc = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                }
                catch
                {
                    defaultConsoleEnc = Encoding.Default;
                }

                var enc = encoding ?? (fileName.IndexOf("sfc", StringComparison.OrdinalIgnoreCase) >= 0
                    ? Encoding.Unicode
                    : (fileName.IndexOf("powershell", StringComparison.OrdinalIgnoreCase) >= 0 ? Encoding.UTF8 : defaultConsoleEnc));
                var psi = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = enc,
                    StandardErrorEncoding = enc
                };

                using (var p = new Process { StartInfo = psi })
                {
                    var outputSb = new StringBuilder();
                    var errorSb = new StringBuilder();

                    using (var outputWaitHandle = new AutoResetEvent(false))
                    using (var errorWaitHandle = new AutoResetEvent(false))
                    {
                        p.OutputDataReceived += (sender, e) =>
                        {
                            if (e.Data == null) outputWaitHandle.Set();
                            else outputSb.AppendLine(e.Data);
                        };
                        p.ErrorDataReceived += (sender, e) =>
                        {
                            if (e.Data == null) errorWaitHandle.Set();
                            else errorSb.AppendLine(e.Data);
                        };

                        p.Start();
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();

                        if (p.WaitForExit(timeoutMs) &&
                            outputWaitHandle.WaitOne(timeoutMs) &&
                            errorWaitHandle.WaitOne(timeoutMs))
                        {
                            res.ExitCode = p.ExitCode;
                            // Eliminar caracteres nulos (\0) residuales de utilidades del sistema como sfc.exe
                            res.StdOut = outputSb.ToString().Replace("\0", "").Trim();
                            res.StdErr = errorSb.ToString().Replace("\0", "").Trim();
                        }
                        else
                        {
                            res.TimedOut = true;
                            res.ExitCode = -1;
                            res.StdErr = "Tiempo de espera agotado (" + timeoutMs + " ms).";
                            try
                            {
                                // Matar todo el árbol de procesos (/T) de forma forzada (/F) para evitar procesos huérfanos
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = "taskkill.exe",
                                    Arguments = string.Format("/PID {0} /T /F", p.Id),
                                    CreateNoWindow = true,
                                    UseShellExecute = false
                                })?.WaitForExit(3000);
                            }
                            catch
                            {
                                try { p.Kill(); } catch { }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                res.ExitCode = -1;
                res.StdErr = ex.Message;
            }
            return res;
        }

        public static string GetPowerShellPath()
        {
            if (Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess)
            {
                string sysnative = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "sysnative", "WindowsPowerShell", "v1.0", "powershell.exe");
                if (System.IO.File.Exists(sysnative)) return sysnative;
            }
            return "powershell.exe";
        }

        public static ProcessResult RunPs(string script, int timeoutMs = 35000)
        {
            return Run(GetPowerShellPath(), Args(script), timeoutMs, Encoding.UTF8);
        }
    }
}
