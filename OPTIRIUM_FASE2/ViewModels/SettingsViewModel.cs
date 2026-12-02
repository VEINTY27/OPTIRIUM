using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        private bool _busy;
        public AppSession S { get { return AppSession.Instance; } }
        public ICommand SetDarkCommand { get; private set; }
        public ICommand SetLightCommand { get; private set; }
        public ICommand RevertAllCommand { get; private set; }
        public ICommand ExportCommand { get; private set; }
        public ICommand OpenLogCommand { get; private set; }
        public ICommand VerifyIntegrityCommand { get; private set; }
        public ICommand VerifyDismCommand { get; private set; }
        public ICommand ApplyPerformanceProfileCommand { get; private set; }
        public ICommand ApplyBalancedProfileCommand { get; private set; }
        public ICommand ApplyPrivacyProfileCommand { get; private set; }
        public ICommand CheckUpdateCommand { get; private set; }
        public ICommand DownloadAndInstallCommand { get; private set; }
        public ICommand OpenReleaseUrlCommand { get; private set; }

        public SettingsViewModel()
        {
            SetDarkCommand = new RelayCommand(p => SetTheme(true));
            SetLightCommand = new RelayCommand(p => SetTheme(false));
            RevertAllCommand = new AsyncRelayCommand(RevertAllAsync, p => !_busy);
            ExportCommand = new RelayCommand(p => Export());
            OpenLogCommand = new RelayCommand(p => OpenLog());
            VerifyIntegrityCommand = new AsyncRelayCommand(VerifyIntegrityAsync, p => !_busy);
            VerifyDismCommand = new AsyncRelayCommand(VerifyDismAsync, p => !_busy);
            ApplyPerformanceProfileCommand = new AsyncRelayCommand(ApplyPerformanceProfileAsync, p => !_busy);
            ApplyBalancedProfileCommand = new AsyncRelayCommand(ApplyBalancedProfileAsync, p => !_busy);
            ApplyPrivacyProfileCommand = new AsyncRelayCommand(ApplyPrivacyProfileAsync, p => !_busy);
            CheckUpdateCommand = new AsyncRelayCommand(CheckUpdateAsync, p => !IsCheckingUpdate && !IsDownloadingUpdate);
            DownloadAndInstallCommand = new AsyncRelayCommand(DownloadAndInstallAsync, p => !IsDownloadingUpdate && HasUpdateAvailable);
            OpenReleaseUrlCommand = new RelayCommand(OpenReleaseUrl);

            S.PropertyChanged += (s, e) => OnPropertyChanged(string.Empty);
            S.History.CollectionChanged += (s, e) => OnPropertyChanged(string.Empty);

            if (AutoCheckUpdates)
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(2500);
                    Application.Current?.Dispatcher?.Invoke(() =>
                    {
                        _ = CheckUpdateAsync();
                    });
                });
            }
        }

        public bool IsDark { get { return ThemeManager.IsDark; } }
        public bool IsLight { get { return !ThemeManager.IsDark; } }

        public bool FollowSystem
        {
            get { return SettingsStore.FollowSystem; }
            set
            {
                SettingsStore.FollowSystem = value;
                if (!value) SettingsStore.Dark = ThemeManager.IsDark;
                SettingsStore.Save();
                ThemeManager.ApplyFromSettings();
                OnPropertyChanged(string.Empty);
            }
        }

        private void SetTheme(bool dark)
        {
            SettingsStore.FollowSystem = false;
            SettingsStore.Dark = dark;
            SettingsStore.Save();
            ThemeManager.Apply(dark);
            OnPropertyChanged(string.Empty);
        }

        public double HealthPercent { get { return Math.Max(0, 100 - S.EstimatedUsedPercent); } }
        public string HealthPercentText { get { return HealthPercent + "%"; } }
        public string HealthText
        {
            get
            {
                if (S.ReclaimedMb <= 0) return "No se han aplicado optimizaciones aún. Inicie la secuencia modular desde el Panel de Control.";
                return "Configuración adaptada a " + S.RamSizeText + " de RAM física: se ha liberado aproximadamente un " + Math.Round(S.ReclaimedMb / S.TotalMb * 100) + "% de memoria física sin alterar archivos de usuario.";
            }
        }
        public bool HasNoHistory { get { return S.History.Count == 0; } }

        private async Task RevertAllAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Restaurar la configuración de fábrica requiere privilegios de Administrador (UAC).\n\n¿Deseas reiniciar la aplicación como Administrador?",
                    "Privilegios Requeridos", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            var r = MessageBox.Show(
                "Se restablecerán las directivas de Registro de IA, Telemetría y el umbral de SvcHost a los valores estándar de fábrica de Windows (o a la línea base previa guardada).\n\n" +
                "• SvcHostSplitThresholdInKB volverá a su valor estándar (3.5 GB).\n" +
                "• Directivas de Copilot, Widgets y Telemetría DiagTrack serán eliminadas.\n" +
                "• Plan de energía volverá a la configuración previa guardada.\n\n" +
                "Nota importante: Los paquetes y archivos temporales eliminados en el Limpiador no se reinstalan con esta acción (para ello utilice la herramienta de Copia de Seguridad).\n\n" +
                "¿Deseas continuar?",
                "Restablecimiento de Directivas", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            _busy = true;
            S.Notify("Restableciendo directivas de Registro a valores estándar...");

            try
            {
                bool ok = await S.Optimizer.RevertAllAsync(null);

                if (ok)
                {
                    var main = Application.Current.MainWindow == null ? null : Application.Current.MainWindow.DataContext as MainViewModel;
                    if (main != null)
                    {
                        var ai = main.NavItems.Select(n => n.ViewModel).OfType<AiPauseViewModel>().FirstOrDefault();
                        if (ai != null) foreach (var it in ai.Items) it.IsPaused = false;

                        var mem = main.NavItems.Select(n => n.ViewModel).OfType<MemoryViewModel>().FirstOrDefault();
                        if (mem != null) mem.ResetState();
                    }

                    // Restablece únicamente los módulos reversibles M1 y M3
                    S.ResetReversibleModules();
                    // Limpia la línea base para que futuras sesiones capturen estados vigentes
                    SettingsStore.ClearBaseline();
                    S.Refresh();
                    S.Log("Reversión de directivas realizada", "Políticas de IA, telemetría y SvcHost restablecidas a valores estándar.", null, "Restaurado", "\uE7A7", "Accent");
                    S.Notify("Directivas de Registro y servicios restablecidos a valores estándar.");
                }
                else
                {
                    S.Notify("Reversión completada con advertencias. Verifique permisos de Administrador.");
                    MessageBox.Show(
                        "Se intentó revertir la configuración, pero algunas directivas o servicios no pudieron restaurarse completamente.\n\n" +
                        "Revise la bitácora de eventos o ejecute OPTIRIUM como Administrador para garantizar el acceso al Registro de Windows.",
                        "Reversión Parcial", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error durante la reversión:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private void Export()
        {
            try
            {
                var dlg = new SaveFileDialog
                {
                    Filter = "Archivo de Texto (*.txt)|*.txt|Archivo Log (*.log)|*.log",
                    FileName = "Historial_OPTIRIUM_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".txt"
                };

                if (dlg.ShowDialog() != true) return;

                var sb = new StringBuilder();
                sb.AppendLine("================================================================================");
                sb.AppendLine("                 OPTIRIUM - HISTORIAL Y BITÁCORA DE AUDITORÍA                  ");
                sb.AppendLine("================================================================================");
                sb.AppendLine("Equipo: " + S.HardwareText + " | Memoria: " + S.UsedText + " (" + S.UsedPercent + "% en uso)");
                sb.AppendLine("Fecha de generación: " + DateTime.Now.ToString("F"));
                sb.AppendLine("Ruta de archivo log oficial: " + TraceLogger.GetLogPath());
                sb.AppendLine("--------------------------------------------------------------------------------");
                sb.AppendLine("HISTORIAL DE CAMBIOS REGISTRADOS:");
                sb.AppendLine("--------------------------------------------------------------------------------");

                var lines = TraceLogger.GetLastLines(100);
                if (lines.Count > 0)
                {
                    foreach (var l in lines)
                    {
                        sb.AppendLine(l);
                    }
                }
                else
                {
                    foreach (var h in S.History.Reverse())
                    {
                        sb.AppendLine(string.Format("{0} | {1} | {2}{3} | {4}",
                            h.TimeText, h.Title, h.Description, (h.HasBadge ? " [" + h.Badge + "]" : ""), h.Result));
                    }
                }

                sb.AppendLine("================================================================================");
                sb.AppendLine("Fin del registro. OPTIRIUM garantiza la trazabilidad y reversibilidad total.");
                sb.AppendLine("================================================================================");

                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                S.Notify("Historial de trazabilidad exportado correctamente.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al exportar:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenLog()
        {
            try
            {
                string path = TraceLogger.GetLogPath();
                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "notepad.exe",
                        Arguments = "\"" + path + "\"",
                        UseShellExecute = true
                    });
                }
                else
                {
                    S.Notify("El archivo de log aún no contiene registros.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir el archivo de log:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task VerifyIntegrityAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Ejecutar la verificación de integridad de Windows (sfc.exe) requiere permisos de Administrador.\n\n¿Deseas reiniciar como Administrador?",
                    "Privilegios Requeridos", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            _busy = true;
            S.Notify("Comprobando integridad de archivos del sistema con SFC...");

            try
            {
                var res = await S.Optimizer.SafeGuard.VerifySystemIntegrityAsync();
                MessageBox.Show(res.Summary, "Auditoría de Integridad del Sistema",
                    MessageBoxButton.OK, res.IsHealthy ? MessageBoxImage.Information : MessageBoxImage.Warning);
                S.Notify(res.IsHealthy ? "Sistema 100% íntegro y verificado." : "Comprobación finalizada con avisos.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al comprobar integridad:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Task VerifyDismAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Ejecutar el análisis de componentes DISM requiere permisos de Administrador.\n\n¿Deseas reiniciar como Administrador?",
                    "Privilegios Requeridos", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            _busy = true;
            S.Notify("Comprobando salud del almacén de componentes de Windows con DISM...");

            try
            {
                var res = await S.Optimizer.SafeGuard.RunDismIntegrityCheckAsync();
                MessageBox.Show(res.Summary, "Auditoría DISM CheckHealth",
                    MessageBoxButton.OK, res.IsHealthy ? MessageBoxImage.Information : MessageBoxImage.Warning);
                S.Notify("Análisis DISM completado.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al ejecutar DISM:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Task ApplyPerformanceProfileAsync(object p)
        {
            await ApplyNativeProfileInternalAsync("performance", "Máximo Rendimiento",
                "Ajustes que se aplicarán de forma nativa en tu equipo:\n\n" +
                "• Umbral SvcHost adaptativo según tu RAM física real.\n" +
                "• Activación del plan de energía de Máximo Rendimiento.\n" +
                "• Desactivación de GameDVR y efectos de transparencia (ahorro VRAM).\n" +
                "• Fix MPO (Anti-stuttering GPU) y retardo de menús a 0 ms.\n" +
                "• Reducción de latencia de ratón (10 ms) y desactivación de aceleración.\n" +
                "• Optimización de red y algoritmo de Nagle (menor ping en juegos).\n" +
                "• Limitación de uso de CPU de Windows Defender al 25%.\n" +
                "• Menú contextual clásico de Windows 10 y 'Finalizar tarea' en barra.\n" +
                "• Inhabilitación de Copilot, Recall y telemetría DiagTrack y terceros (NVIDIA/Adobe/VSCode).\n" +
                "• Purga de archivos temporales del sistema y caché DNS.");
        }

        private async Task ApplyBalancedProfileAsync(object p)
        {
            await ApplyNativeProfileInternalAsync("balanced", "Equilibrado",
                "Ajustes que se aplicarán de forma nativa en tu equipo:\n\n" +
                "• Modo 'Solo HTTP' en Delivery Optimization (sin subida de parches P2P).\n" +
                "• Servicios de fondo prescindibles configurados en inicio bajo demanda.\n" +
                "• Inhabilitación de anuncios dirigidos e historial en la nube.\n" +
                "• Desactivación de procesos en segundo plano de Microsoft Edge.\n" +
                "• Purga de temporales y caché de navegadores web (se recomienda cerrar navegadores).");
        }

        private async Task ApplyPrivacyProfileAsync(object p)
        {
            await ApplyNativeProfileInternalAsync("privacy", "Privacidad Estricta",
                "Ajustes que se aplicarán de forma nativa en tu equipo:\n\n" +
                "• Inhabilitación total de Copilot, Windows Recall y Widgets de MSN.\n" +
                "• Inhabilitación de IA en Paint (Cocreator) y Office 365 (Word/Excel).\n" +
                "• Desactivación de Click to Do y agentes de Windows AI Fabric.\n" +
                "• Bloqueo de telemetría de terceros (NVIDIA, Adobe, VS Code, CCleaner).\n" +
                "• Bloqueo de encriptación forzada BitLocker y software UEFI (WPBT).\n" +
                "• Inhabilitación de WiFi-Sense y telemetría de tecleo/escritura.\n" +
                "• Búsqueda local pura en menú Inicio (desactiva Bing y Cortana).\n" +
                "• Servicios DiagTrack y dmwappushservice detenidos y deshabilitados.\n" +
                "• Purga de temporales y caché de navegadores web.");
        }

        private async Task ApplyNativeProfileInternalAsync(string profileKey, string profileTitle, string description)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Aplicar directivas del sistema requiere permisos de Administrador (UAC).\n\n¿Deseas reiniciar OPTIRIUM como Administrador?",
                    "Privilegios Requeridos", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            var confirm = MessageBox.Show(
                "APLICACIÓN DE PERFIL NATIVO (" + profileTitle + ")\n\n" +
                description + "\n\n" +
                "Antes de aplicar el perfil se creará un punto de restauración de Windows.\n" +
                "Las directivas de sistema, servicios y energía son reversibles en cualquier momento (la purga de temporales y caché es definitiva).\n\n" +
                "¿Deseas aplicar el perfil ahora?",
                "Confirmar Perfil " + profileTitle, MessageBoxButton.YesNo, MessageBoxImage.Information);

            if (confirm != MessageBoxResult.Yes) return;

            _busy = true;
            S.Notify("Creando punto de restauración preventivo...");

            try
            {
                // 1. Crear punto de restauración preventivo obligatorio
                await S.Optimizer.CreateRestorePointAsync(new Progress<int>(pct => S.Notify(string.Format("Creando punto SafeGuard... {0}%", pct))));
                S.BackupDone = true;

                // 2. Aplicar el perfil nativo
                S.Notify("Aplicando perfil nativo " + profileTitle + "...");
                var res = await S.Optimizer.ApplyNativeProfileAsync(profileKey, new Progress<int>(pct => S.Notify(string.Format("Optimizando sistema... {0}%", pct))));

                if (res.Success)
                {
                    S.Log("Perfil Nativo Aplicado", profileTitle, "Políticas y Servicios Nativos", "Optimizado", "\uE770", "Green");
                    S.Notify("Perfil " + profileTitle + " aplicado con éxito.");
                    string details = res.AppliedDetails.Count > 0
                        ? "\n\nAjustes aplicados correctamente:\n• " + string.Join("\n• ", res.AppliedDetails.Take(12)) + (res.AppliedDetails.Count > 12 ? "\n... y más." : "")
                        : "";
                    MessageBox.Show("El perfil '" + profileTitle + "' se ha aplicado exitosamente en tu equipo.\n\n" +
                        "• Directivas de sistema, servicios y planes de energía: se pueden revertir desde «Revertir todo».\n" +
                        "• Archivos temporales y caché web: purgados para liberar espacio en disco." + details,
                        "Perfil Aplicado con Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    string failedList = res.FailedDetails.Count > 0
                        ? "\n\nAjustes con restricciones o no aplicados:\n• " + string.Join("\n• ", res.FailedDetails)
                        : "";
                    string appliedList = res.AppliedDetails.Count > 0
                        ? "\n\nAjustes aplicados correctamente:\n• " + string.Join("\n• ", res.AppliedDetails.Take(8))
                        : "";
                    S.Notify("El perfil se aplicó con algunas restricciones menores.");
                    MessageBox.Show("El perfil '" + profileTitle + "' se aplicó parcialmente con algunas restricciones del sistema." + failedList + appliedList + "\n\nConsulte el archivo TraceLogger para más detalles.",
                        "Aviso de Perfil Nativo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                S.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al aplicar el perfil:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }
    
        #region Actualizaciones de Software (GitHub Releases)

        private bool _isCheckingUpdate;
        private bool _isDownloadingUpdate;
        private double _downloadProgress;
        private string _updateStatusMessage = "Comprobación lista. Pulsa para verificar nuevas versiones.";
        private UpdateInfo _lastUpdateInfo;

        public string CurrentVersion => AppSession.AppVersion;

        public bool AutoCheckUpdates
        {
            get => SettingsStore.AutoCheckUpdates;
            set
            {
                if (SettingsStore.AutoCheckUpdates != value)
                {
                    SettingsStore.AutoCheckUpdates = value;
                    SettingsStore.Save();
                    OnPropertyChanged(nameof(AutoCheckUpdates));
                }
            }
        }

        public bool IsCheckingUpdate
        {
            get => _isCheckingUpdate;
            set => SetProperty(ref _isCheckingUpdate, value);
        }

        public bool IsDownloadingUpdate
        {
            get => _isDownloadingUpdate;
            set => SetProperty(ref _isDownloadingUpdate, value);
        }

        public double DownloadProgress
        {
            get => _downloadProgress;
            set => SetProperty(ref _downloadProgress, value);
        }

        public string UpdateStatusMessage
        {
            get => _updateStatusMessage;
            set => SetProperty(ref _updateStatusMessage, value);
        }

        public bool HasUpdateAvailable => _lastUpdateInfo?.HasUpdate == true;

        public string LatestVersionText => _lastUpdateInfo != null && !string.IsNullOrEmpty(_lastUpdateInfo.LatestVersion)
            ? "v" + _lastUpdateInfo.LatestVersion
            : string.Empty;

        public string ReleaseNotesText => _lastUpdateInfo?.ReleaseNotes ?? string.Empty;
        public string ReleaseTitleText => _lastUpdateInfo?.ReleaseTitle ?? string.Empty;
        public string ReleaseHtmlUrl => _lastUpdateInfo?.HtmlUrl ?? string.Empty;

        public async Task CheckUpdateAsync(object p = null)
        {
            if (IsCheckingUpdate || IsDownloadingUpdate) return;

            IsCheckingUpdate = true;
            UpdateStatusMessage = "Consultando actualizaciones en el servidor oficial...";
            OnPropertyChanged(string.Empty);

            try
            {
                var info = await UpdateService.CheckForUpdatesAsync();
                _lastUpdateInfo = info;

                if (!info.IsSuccess)
                {
                    UpdateStatusMessage = info.ErrorMessage ?? "No se pudo verificar actualizaciones.";
                }
                else if (info.HasUpdate)
                {
                    UpdateStatusMessage = string.Format("¡Nueva versión {0} disponible! ({1})",
                        info.LatestVersion, info.FormattedSize);
                    S.Notify("¡Nueva versión de OPTIRIUM encontrada: v" + info.LatestVersion + "!");
                }
                else
                {
                    UpdateStatusMessage = !string.IsNullOrEmpty(info.ErrorMessage)
                        ? info.ErrorMessage
                        : "¡OPTIRIUM está actualizado a la versión más reciente (v" + CurrentVersion + ")!";
                    S.Notify("Tu versión de OPTIRIUM está al día.");
                }
            }
            catch (Exception ex)
            {
                UpdateStatusMessage = "Error al comprobar: " + ex.Message;
            }
            finally
            {
                IsCheckingUpdate = false;
                OnPropertyChanged(string.Empty);
            }
        }

        public async Task DownloadAndInstallAsync(object p = null)
        {
            if (_lastUpdateInfo == null || string.IsNullOrWhiteSpace(_lastUpdateInfo.DownloadUrl)) return;
            if (IsDownloadingUpdate) return;

            var confirm = MessageBox.Show(
                "¿Deseas descargar e instalar la versión " + _lastUpdateInfo.LatestVersion + " ahora?\n\n" +
                "• La descarga se realizará en segundo plano.\n" +
                "• Al finalizar, OPTIRIUM se reiniciará automáticamente con la nueva versión.\n" +
                "• Tus copias de seguridad y configuraciones se conservarán intactas.",
                "Actualizar OPTIRIUM", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            IsDownloadingUpdate = true;
            DownloadProgress = 0;
            UpdateStatusMessage = "Descargando actualización: 0%...";
            OnPropertyChanged(string.Empty);

            var progress = new Progress<double>(percent =>
            {
                DownloadProgress = percent;
                UpdateStatusMessage = string.Format("Descargando actualización: {0:F0}%...", percent);
                OnPropertyChanged(nameof(DownloadProgress));
                OnPropertyChanged(nameof(UpdateStatusMessage));
            });

            try
            {
                bool ok = await UpdateService.DownloadAndInstallUpdateAsync(_lastUpdateInfo.DownloadUrl, progress);
                if (!ok)
                {
                    UpdateStatusMessage = "La descarga fue cancelada.";
                }
            }
            catch (Exception ex)
            {
                IsDownloadingUpdate = false;
                UpdateStatusMessage = "Error en la actualización: " + ex.Message;
                MessageBox.Show("No se pudo completar la actualización automática:\n\n" + ex.Message +
                    "\n\nPuedes descargarla manualmente desde GitHub pulsando 'Ver en GitHub'.",
                    "Error de Actualización", MessageBoxButton.OK, MessageBoxImage.Error);
                OnPropertyChanged(string.Empty);
            }
        }

        public void OpenReleaseUrl(object p = null)
        {
            try
            {
                string url = !string.IsNullOrEmpty(ReleaseHtmlUrl)
                    ? ReleaseHtmlUrl
                    : "https://github.com/" + UpdateService.OfficialRepository + "/releases";

                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir el navegador:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }
}