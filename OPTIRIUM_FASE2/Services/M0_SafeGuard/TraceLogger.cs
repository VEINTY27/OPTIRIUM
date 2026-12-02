using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OPTIRIUM_FASE2.Services.M0_SafeGuard
{
    /// <summary>
    /// Servicio estático de trazabilidad de operaciones.
    /// Registra cada acción de los módulos M0–M4 en optirium_trace.log.
    /// Formato por línea: [ISO8601] | Módulo | Acción | ValorPrevio | Estado | Detalle
    /// </summary>
    public static class TraceLogger
    {
        private static readonly string AppDataLogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Optirium", "optirium_trace.log");

        private static readonly object _lock = new object();

        public static event Action<string, string, string, bool, string> LogAdded;

        static TraceLogger()
        {
            try
            {
                string dir = Path.GetDirectoryName(AppDataLogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }
            catch
            {
                // Un fallo de E/S inicial nunca debe tumbar la aplicación
            }
        }

        /// <summary>
        /// Registra una entrada en el archivo de trazabilidad tanto en %LocalAppData%\Optirium
        /// como en la carpeta base de ejecución.
        /// </summary>
        public static void Log(string module, string action, string previousValue, bool success, string detail = "")
        {
            try
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
                string estado = success ? "ÉXITO" : "FALLO";
                string line = string.Format("[{0}] | {1,-6} | {2,-55} | Previo: {3,-20} | {4}",
                    timestamp, module, action, previousValue, estado);

                if (!string.IsNullOrWhiteSpace(detail))
                {
                    line += " | " + detail;
                }

                lock (_lock)
                {
                    // 1. Rotación preventiva si el archivo excede 2 MB (2.000.000 bytes)
                    try
                    {
                        if (File.Exists(AppDataLogPath))
                        {
                            var fi = new FileInfo(AppDataLogPath);
                            if (fi.Length > 2000000)
                            {
                                string oldPath = AppDataLogPath + ".old";
                                if (File.Exists(oldPath)) File.Delete(oldPath);
                                File.Move(AppDataLogPath, oldPath);
                            }
                        }
                    }
                    catch { }

                    // 2. Guardar en %LocalAppData%\Optirium\optirium_trace.log
                    try
                    {
                        File.AppendAllText(AppDataLogPath, line + Environment.NewLine, Encoding.UTF8);
                    }
                    catch { }
                }

                LogAdded?.Invoke(module, action, previousValue, success, detail);
            }
            catch
            {
                // El logger nunca debe propagar excepciones que interrumpan la operación principal
            }
        }

        /// <summary>
        /// Devuelve las últimas líneas de la bitácora.
        /// </summary>
        public static List<string> GetLastLines(int count = 50)
        {
            var result = new List<string>();
            try
            {
                if (!File.Exists(AppDataLogPath)) return result;

                lock (_lock)
                {
                    var queue = new Queue<string>(count);
                    foreach (var line in File.ReadLines(AppDataLogPath, Encoding.UTF8))
                    {
                        if (queue.Count >= count) queue.Dequeue();
                        queue.Enqueue(line);
                    }
                    result.AddRange(queue);
                }
            }
            catch { }
            return result;
        }

        public static string GetLogPath() => AppDataLogPath;

        public static void Clear()
        {
            lock (_lock)
            {
                try { File.WriteAllText(AppDataLogPath, string.Empty, Encoding.UTF8); } catch { }
            }
        }
    }
}
