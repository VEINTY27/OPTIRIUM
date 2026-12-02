using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.Services
{
    public class UpdateInfo
    {
        public bool IsSuccess { get; set; }
        public bool HasUpdate { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string ReleaseTitle { get; set; }
        public string ReleaseNotes { get; set; }
        public string DownloadUrl { get; set; }
        public string HtmlUrl { get; set; }
        public string FileName { get; set; }
        public long FileSizeBytes { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string ErrorMessage { get; set; }

        public string FormattedSize
        {
            get
            {
                if (FileSizeBytes <= 0) return "Desconocido";
                double mb = (double)FileSizeBytes / (1024 * 1024);
                return string.Format("{0:F1} MB", mb);
            }
        }
    }

    /// <summary>
    /// Servicio de actualización automática y comprobación de nuevas versiones
    /// de OPTIRIUM mediante la API oficial de GitHub Releases.
    /// </summary>
    public static class UpdateService
    {
        private static readonly HttpClient HttpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("OPTIRIUM", AppSession.AppVersion));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.v3+json"));
            return client;
        }

        public const string OfficialRepository = "VEINTY27/OPTIRIUM";

        /// <summary>
        /// Comprueba si existe una versión más reciente publicada en el repositorio oficial de GitHub Releases.
        /// </summary>
        public static async Task<UpdateInfo> CheckForUpdatesAsync(string customRepo = null)
        {
            var info = new UpdateInfo
            {
                CurrentVersion = AppSession.AppVersion,
                IsSuccess = false
            };

            string repo = !string.IsNullOrWhiteSpace(customRepo) ? customRepo.Trim() : OfficialRepository;

            try
            {
                string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
                using (var request = new HttpRequestMessage(HttpMethod.Get, apiUrl))
                {
                    using (var response = await HttpClient.SendAsync(request))
                    {
                        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                        {
                            info.IsSuccess = true;
                            info.HasUpdate = false;
                            info.ErrorMessage = "No se encontraron nuevas actualizaciones disponibles en el servidor.";
                            return info;
                        }

                        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                        {
                            info.ErrorMessage = "Límite de solicitudes de la API de GitHub alcanzado temporalmente. Intenta nuevamente más tarde.";
                            return info;
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            info.ErrorMessage = "Respuesta del servidor GitHub: " + (int)response.StatusCode + " (" + response.ReasonPhrase + ")";
                            return info;
                        }

                        string json = await response.Content.ReadAsStringAsync();
                        using (var doc = JsonDocument.Parse(json))
                        {
                            var root = doc.RootElement;

                            string rawTag = root.TryGetProperty("tag_name", out var tagElem) ? tagElem.GetString() : string.Empty;
                            string name = root.TryGetProperty("name", out var nameElem) ? nameElem.GetString() : rawTag;
                            string body = root.TryGetProperty("body", out var bodyElem) ? bodyElem.GetString() : string.Empty;
                            string htmlUrl = root.TryGetProperty("html_url", out var htmlElem) ? htmlElem.GetString() : string.Empty;

                            DateTime? published = null;
                            if (root.TryGetProperty("published_at", out var pubElem) && pubElem.TryGetDateTime(out var dt))
                            {
                                published = dt;
                            }

                            string cleanLatestVersion = CleanVersionString(rawTag);
                            info.LatestVersion = cleanLatestVersion;
                            info.ReleaseTitle = name;
                            info.ReleaseNotes = body;
                            info.HtmlUrl = htmlUrl;
                            info.PublishedAt = published;

                            // Buscar el archivo instalador .exe en los assets del release
                            if (root.TryGetProperty("assets", out var assetsElem) && assetsElem.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var asset in assetsElem.EnumerateArray())
                                {
                                    string assetName = asset.TryGetProperty("name", out var an) ? an.GetString() : string.Empty;
                                    string downloadUrl = asset.TryGetProperty("browser_download_url", out var du) ? du.GetString() : string.Empty;
                                    long size = asset.TryGetProperty("size", out var sz) ? sz.GetInt64() : 0;

                                    if (!string.IsNullOrEmpty(assetName) && assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                                    {
                                        info.FileName = assetName;
                                        info.DownloadUrl = downloadUrl;
                                        info.FileSizeBytes = size;
                                        break; // Encontramos el instalador
                                    }
                                }
                            }

                            // Si no hay assets directos pero hay release, fallback a la URL del release en GitHub
                            if (string.IsNullOrEmpty(info.DownloadUrl))
                            {
                                info.DownloadUrl = htmlUrl;
                            }

                            info.HasUpdate = IsVersionNewer(info.CurrentVersion, cleanLatestVersion);
                            info.IsSuccess = true;
                            return info;
                        }
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                info.ErrorMessage = "No se pudo conectar a GitHub. Verifica tu conexión a Internet: " + ex.Message;
                return info;
            }
            catch (Exception ex)
            {
                info.ErrorMessage = "Error al procesar la actualización: " + ex.Message;
                return info;
            }
        }

        /// <summary>
        /// Descarga el instalador del release directamente y lo ejecuta en modo silencioso (/SILENT),
        /// reemplazando la versión actual en Program Files y reiniciando OPTIRIUM.
        /// </summary>
        public static async Task<bool> DownloadAndInstallUpdateAsync(string downloadUrl, IProgress<double> progress = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(downloadUrl)) return false;

            Uri dlUri;
            if (!Uri.TryCreate(downloadUrl, UriKind.Absolute, out dlUri) || dlUri.Scheme != Uri.UriSchemeHttps ||
                !(dlUri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                  dlUri.Host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase) ||
                  dlUri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("La dirección de descarga no es una URL HTTPS de GitHub. Por seguridad no se descargará.");
            }

            string tempSetupPath = Path.Combine(Path.GetTempPath(), "OPTIRIUM_Setup_Update_" + Guid.NewGuid().ToString("N") + ".exe");

            try
            {
                using (var response = await HttpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    response.EnsureSuccessStatusCode();

                    long totalBytes = response.Content.Headers.ContentLength ?? -1;

                    using (var contentStream = await response.Content.ReadAsStreamAsync(ct))
                    using (var fileStream = new FileStream(tempSetupPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
                    {
                        var buffer = new byte[8192];
                        long totalRead = 0;
                        int bytesRead;

                        while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
                        {
                            await fileStream.WriteAsync(buffer, 0, bytesRead, ct);
                            totalRead += bytesRead;

                            if (totalBytes > 0 && progress != null)
                            {
                                double percent = (double)totalRead / totalBytes * 100.0;
                                progress.Report(percent);
                            }
                        }
                    }
                }

                // Verificar que el instalador descargado exista y tenga tamaño coherente (> 1 MB)
                var fi = new FileInfo(tempSetupPath);
                if (!fi.Exists || fi.Length < 1024 * 1024)
                {
                    throw new InvalidOperationException("El instalador descargado está dañado o incompleto.");
                }

                // El instalador se ejecutará con permisos de administrador: se muestra su origen y su SHA-256 para que el usuario lo compare
                string sha256;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                using (var fsHash = File.OpenRead(tempSetupPath))
                {
                    sha256 = BitConverter.ToString(sha.ComputeHash(fsHash)).Replace("-", "").ToLowerInvariant();
                }
                bool ejecutar = false;
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var r = MessageBox.Show(
                        "Se descargó un instalador desde:\n" + dlUri.Host + "\n\nSHA-256:\n" + sha256 +
                        "\n\nComprueba que coincida con el publicado en la página oficial del release antes de continuar.\n\n" +
                        "¿Ejecutar el instalador con permisos de administrador?",
                        "Verificar actualización", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    ejecutar = (r == MessageBoxResult.Yes);
                });
                if (!ejecutar)
                {
                    try { File.Delete(tempSetupPath); } catch { }
                    return false;
                }

                // Ejecutar Inno Setup en modo silencioso y reiniciar la app automáticamente
                var psi = new ProcessStartInfo
                {
                    FileName = tempSetupPath,
                    Arguments = "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
                    UseShellExecute = true
                };

                Process.Start(psi);

                // Cerrar la instancia actual para que Inno Setup pueda sobreescribir el archivo en Program Files
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Application.Current.Shutdown();
                });

                return true;
            }
            catch (OperationCanceledException)
            {
                try { if (File.Exists(tempSetupPath)) File.Delete(tempSetupPath); } catch { }
                return false;
            }
            catch (Exception ex)
            {
                TraceLogger.Log("Update", "Fallo al descargar e instalar actualización", "n/a", false, ex.Message);
                try { if (File.Exists(tempSetupPath)) File.Delete(tempSetupPath); } catch { }
                throw;
            }
        }

        /// <summary>
        /// Compara versiones semánticas (ej. '2.1.0' vs '2.0.0').
        /// </summary>
        public static bool IsVersionNewer(string currentStr, string latestStr)
        {
            if (string.IsNullOrWhiteSpace(latestStr)) return false;
            if (string.IsNullOrWhiteSpace(currentStr)) return true;

            string cClean = CleanVersionString(currentStr);
            string lClean = CleanVersionString(latestStr);

            if (Version.TryParse(cClean, out var cVer) && Version.TryParse(lClean, out var lVer))
            {
                return lVer > cVer;
            }

            // Fallback a comparación de partes numéricas si no cumple formato estándar System.Version
            try
            {
                var cParts = cClean.Split('.');
                var lParts = lClean.Split('.');
                int len = Math.Max(cParts.Length, lParts.Length);

                for (int i = 0; i < len; i++)
                {
                    int cVal = (i < cParts.Length && int.TryParse(cParts[i], out int cv)) ? cv : 0;
                    int lVal = (i < lParts.Length && int.TryParse(lParts[i], out int lv)) ? lv : 0;

                    if (lVal > cVal) return true;
                    if (lVal < cVal) return false;
                }
            }
            catch { }

            return false;
        }

        private static string CleanVersionString(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "0.0.0";
            string clean = raw.Trim().TrimStart('v', 'V');
            int dashIndex = clean.IndexOf('-');
            if (dashIndex > 0)
            {
                clean = clean.Substring(0, dashIndex);
            }
            return clean;
        }
    }
}
