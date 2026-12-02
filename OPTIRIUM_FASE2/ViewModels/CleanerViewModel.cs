using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M2_Debloater;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class CleanerViewModel : ViewModelBase
    {
        private bool _busy;
        public AppSession S { get { return AppSession.Instance; } }
        public ObservableCollection<CleanItem> Items { get; private set; }
        public ICommand SelectAllCommand { get; private set; }
        public ICommand ClearAllCommand { get; private set; }
        public ICommand CleanCommand { get; private set; }
        public ICommand GoToSafeGuardCommand { get; private set; }

        public ICommand UninstallOneDriveCommand { get; private set; }
        public ICommand DebloatEdgeCommand { get; private set; }
        public ICommand DebloatBraveCommand { get; private set; }
        public ICommand RunSfcCommand { get; private set; }
        public ICommand RunDismCommand { get; private set; }
        public ICommand ResetNetworkCommand { get; private set; }
        public ICommand RunCleanmgrCommand { get; private set; }

        private string _maintenanceStatus = "Listo para comprobación de sistema.";
        public string MaintenanceStatus
        {
            get => _maintenanceStatus;
            set => SetProperty(ref _maintenanceStatus, value);
        }

        public bool IsLockedBySafeGuard => !S.IsProtected;

        public CleanerViewModel()
        {
            Items = new ObservableCollection<CleanItem>
            {
                new CleanItem { Id = "Solitaire",     Title = "Microsoft Solitaire y Juegos Patrocinados", Description = "Juegos precargados con publicidad y telemetría de Xbox Live.", Icon = "\uE7FC", SizeMb = 340, IsSelected = true },
                new CleanItem { Id = "BingNews",      Title = "Noticias de MSN, Finanzas y Deportes", Description = "Servicios de noticias con publicidad integrada y consumo de red.", Icon = "\uE8A1", SizeMb = 180, IsSelected = true },
                new CleanItem { Id = "FeedbackHub",   Title = "Centro de Comentarios (Feedback)", Description = "Herramienta de recolección de telemetría y diagnósticos.", Icon = "\uE939", SizeMb = 120, IsSelected = true },
                new CleanItem { Id = "Tips",          Title = "Sugerencias y Novedades de Windows", Description = "Avisos emergentes y notificaciones promocionales del sistema.", Icon = "\uEA80", SizeMb = 95, IsSelected = true },
                new CleanItem { Id = "TikTokPromo",   Title = "Aplicaciones Patrocinadas de Fábrica", Description = "Accesos directos y paquetes AppX promocionales preinstalados (TikTok, Spotify, Netflix, redes). Desmarcado por defecto para no eliminar apps de uso personal.", Icon = "\uE8EA", SizeMb = 250, IsSelected = false },
                new CleanItem { Id = "BrowserCache",  Title = "Caché de Navegadores Web (Chrome, Edge, Firefox, Brave)", Description = "Purga de caché web y archivos temporales de navegación. Recomendado cerrar los navegadores antes de limpiar.", Icon = "\uE774", SizeMb = 420, IsSelected = false },
                new CleanItem { Id = "TempFiles",     Title = "Archivos Temporales y Caché", Description = "Purga de %TEMP%, Windows\\Temp y caché DNS. No toca tu carpeta Descargas.", Icon = "\uE74D", SizeMb = 350, IsSelected = true },
                new CleanItem { Id = "RecycleBin",    Title = "Papelera de Reciclaje (Opcional)", Description = "Vaciado definitivo de archivos en la papelera de Windows. Desmarcado por defecto.", Icon = "\uE74D", SizeMb = 0, IsSelected = false },
                new CleanItem { Id = "UserDownloads", Title = "Carpeta Descargas (Opcional)", Description = "Archivos en C:\\Users\\...\\Downloads. Opcional, desmarcado por defecto.", Icon = "\uE896", SizeMb = 0, IsSelected = false }
            };

            foreach (var it in Items)
            {
                it.PropertyChanged += (s, e) => OnPropertyChanged(string.Empty);
            }

            SelectAllCommand = new RelayCommand(p =>
            {
                foreach (var i in Items.Where(x => !x.IsCleaned))
                {
                    // La carpeta Descargas, la Papelera y la Caché de navegadores son opcionales; se excluyen de la selección masiva
                    if (i.Id == "UserDownloads" || i.Id == "RecycleBin" || i.Id == "BrowserCache") continue;
                    i.IsSelected = true;
                }
            });
            ClearAllCommand = new RelayCommand(p =>
            {
                foreach (var i in Items) i.IsSelected = false;
            });
            CleanCommand = new AsyncRelayCommand(CleanAsync, p => !_busy && SelectedCount > 0);
            GoToSafeGuardCommand = new RelayCommand(p => S.RequestNavigate("backup"));

            UninstallOneDriveCommand = new AsyncRelayCommand(UninstallOneDriveAsync, p => !_busy);
            DebloatEdgeCommand = new AsyncRelayCommand(DebloatEdgeAsync, p => !_busy);
            DebloatBraveCommand = new AsyncRelayCommand(DebloatBraveAsync, p => !_busy);
            RunSfcCommand = new AsyncRelayCommand(RunSfcAsync, p => !_busy);
            RunDismCommand = new AsyncRelayCommand(RunDismAsync, p => !_busy);
            ResetNetworkCommand = new AsyncRelayCommand(ResetNetworkAsync, p => !_busy);
            RunCleanmgrCommand = new AsyncRelayCommand(RunCleanmgrAsync, p => !_busy);

            // Escanear el sistema real para detectar las apps instaladas y tamaño de temporales
            ScanSystemAsync();
        }

        private async void ScanSystemAsync()
        {
            try
            {
                // Calcular tamaño real de archivos temporales de forma tolerante a permisos
                long tempBytes = await Task.Run(() => S.Optimizer.Debloater.CalculateTempFilesSize());
                int tempMb = (int)(tempBytes / (1024 * 1024));
                var tempItem = Items.FirstOrDefault(i => i.Id == "TempFiles");
                if (tempItem != null)
                {
                    tempItem.SizeMb = Math.Max(20, tempMb);
                }

                // Calcular tamaño real de la Papelera de Reciclaje
                long binBytes = await Task.Run(() => S.Optimizer.Debloater.CalculateRecycleBinSize());
                var binItem = Items.FirstOrDefault(i => i.Id == "RecycleBin");
                if (binItem != null)
                {
                    if (binBytes < 0)
                    {
                        binItem.SizeMb = -1;
                        binItem.CustomSizeText = "No disponible";
                    }
                    else
                    {
                        int binMb = (int)(binBytes / (1024 * 1024));
                        binItem.SizeMb = binMb;
                        binItem.CustomSizeText = null;
                    }
                }

                // Calcular tamaño real de la carpeta de Descargas personal del usuario
                long dlBytes = await Task.Run(() => S.Optimizer.Debloater.CalculateUserDownloadsSize());
                int dlMb = (int)(dlBytes / (1024 * 1024));
                var dlItem = Items.FirstOrDefault(i => i.Id == "UserDownloads");
                if (dlItem != null)
                {
                    dlItem.SizeMb = dlMb;
                }

                // Calcular tamaño real de la caché de navegadores web
                long browserBytes = await Task.Run(() => S.Optimizer.Debloater.CalculateBrowserCacheSize());
                int browserMb = (int)(browserBytes / (1024 * 1024));
                var browserItem = Items.FirstOrDefault(i => i.Id == "BrowserCache");
                if (browserItem != null)
                {
                    browserItem.SizeMb = Math.Max(50, browserMb);
                }

                // Detectar catálogo completo de paquetes instalados por ID canónico (incluye paquetes de bibib.json)
                var cat = await S.Optimizer.Debloater.GetCatalogAsync();
                foreach (var c in cat)
                {
                    var existing = Items.FirstOrDefault(i => i.Id.Equals(c.Id, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        if (!c.IsInstalled)
                        {
                            existing.IsCleaned = true;
                            existing.IsSelected = false;
                        }
                        else
                        {
                            existing.SizeMb = c.EstimatedMb;
                        }
                    }
                    else if (c.IsInstalled)
                    {
                        // Paquete adicional instalado detectado dinámicamente (desmarcado por defecto para no eliminar apps de usuario)
                        var newItem = new CleanItem
                        {
                            Id = c.Id,
                            Title = c.DisplayName,
                            Description = c.Description,
                            Icon = c.Icon,
                            SizeMb = c.EstimatedMb,
                            IsSelected = false
                        };
                        newItem.PropertyChanged += (s, e) => OnPropertyChanged(string.Empty);
                        Items.Insert(0, newItem);
                    }
                }

                OnPropertyChanged(string.Empty);
            }
            catch { }
        }

        private IEnumerable<CleanItem> Pending { get { return Items.Where(i => !i.IsCleaned); } }
        public int PendingCount { get { return Pending.Count(); } }
        public int SelectedCount { get { return Pending.Count(i => i.IsSelected); } }
        public int SelectedMb { get { return Pending.Where(i => i.IsSelected && i.SizeMb > 0).Sum(i => i.SizeMb); } }
        public int PendingMb { get { return Pending.Where(i => i.SizeMb > 0).Sum(i => i.SizeMb); } }
        public double SelectedPercent { get { return PendingMb == 0 ? 0 : Math.Round(SelectedMb * 100.0 / PendingMb); } }
        public string SelectedPercentText { get { return SelectedPercent + "%"; } }
        public string SizeText { get { return "~" + (SelectedMb / 1024.0).ToString("0.0") + " GB"; } }

        public string HeadTitle
        {
            get { return PendingCount == 0 ? "Sistema depurado" : PendingCount + " elementos prescindibles detectados"; }
        }
        public string HeadHighlight
        {
            get { return PendingCount == 0 ? "" : "• Espacio recuperable: ~" + (SelectedMb / 1024.0).ToString("0.0") + " GB"; }
        }
        public string ButtonText
        {
            get { return PendingCount == 0 ? "Limpieza completada" : "Limpiar Sistema (" + SelectedCount + " seleccionados)"; }
        }

        private async Task CleanAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "OPTIRIUM se está ejecutando con permisos de usuario estándar.\n\n" +
                    "• La limpieza se aplicará de forma segura a los paquetes de tu usuario y a tu carpeta temporal personal.\n" +
                    "• Para desinstalar paquetes a nivel de todo el sistema (-AllUsers) y purgar la caché de Windows, se recomienda ejecutar como Administrador.\n\n" +
                    "¿Deseas reiniciar la aplicación como Administrador (UAC)?\n" +
                    "(Selecciona 'No' para continuar con la limpieza en tu usuario actual sin errores de permisos)",
                    "Permisos de Limpieza", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

                if (ask == MessageBoxResult.Cancel)
                {
                    return;
                }
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                    return;
                }
            }

            if (!S.IsProtected && S.IsAdministrator)
            {
                var askRp = MessageBox.Show(
                    "SE RECOMIENDA UN RESPALDO:\n\n" +
                    "Se recomienda crear un Punto de Restauración en «Copia de Seguridad» antes de desinstalar paquetes o depurar archivos.\n\n" +
                    "¿Deseas ir a Copia de Seguridad para crear el punto de restauración ahora?",
                    "Punto de restauración recomendado", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (askRp == MessageBoxResult.Yes)
                {
                    S.RequestNavigate("backup");
                    return;
                }
            }

            var chosen = Pending.Where(i => i.IsSelected).ToList();
            if (chosen.Count == 0) return;

            bool hasDownloads = chosen.Any(i => i.Id == "UserDownloads");
            bool hasRecycleBin = chosen.Any(i => i.Id == "RecycleBin");

            string extraWarning = "";
            if (hasDownloads)
            {
                extraWarning += "\n• AVISO: Ha seleccionado la carpeta 'Descargas'. Los archivos en ella se eliminarán permanentemente.";
            }
            if (hasRecycleBin)
            {
                extraWarning += "\n• AVISO: Ha seleccionado la Papelera de Reciclaje. Sus archivos se vaciarán de forma irreversible.";
            }
            if (!hasDownloads && !hasRecycleBin)
            {
                extraWarning = "\n\nNota de Seguridad: Tus archivos personales y tu carpeta Descargas permanecen intactos.";
            }
            else
            {
                extraWarning = "\n\nAdvertencia de datos:" + extraWarning;
            }

            var r = MessageBox.Show(
                "Se procesarán " + chosen.Count + " elementos seleccionados (~" + (chosen.Sum(i => i.SizeMb) / 1024.0).ToString("0.0") + " GB)." +
                extraWarning + "\n\n¿Deseas continuar?",
                "Confirmación de Limpieza Segura", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            _busy = true;
            S.Notify("Desinstalando paquetes AppX y purgando archivos temporales...");

            try
            {
                var cleanResult = await S.Optimizer.CleanAsync(chosen, null);

                // Marcar como limpiados SOLO los elementos que se procesaron con éxito
                foreach (var i in chosen)
                {
                    if (cleanResult.CleanedIds.Contains(i.Id))
                    {
                        i.IsCleaned = true;
                        i.IsSelected = false;
                    }
                }

                S.CleanDone = Items.Any(i => i.IsCleaned);

                double tempMb = cleanResult.TempBytesCleaned / (1024.0 * 1024.0);
                string summaryMsg = string.Format("{0} paquetes removidos, {1:0.0} MB de temporales depurados",
                    cleanResult.PackagesRemoved, tempMb);

                S.Log("Limpieza del Sistema ejecutada", summaryMsg,
                    cleanResult.CleanedIds.Count + " items", "Depurado", "\uE74D", "Accent");

                S.Refresh();
                S.Notify("Limpieza completada: " + summaryMsg + ".");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error durante la limpieza:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task UninstallOneDriveAsync(object param)
        {
            var confirm = MessageBox.Show(
                "¿Deseas desinstalar Microsoft OneDrive por completo?\n\n" +
                "• Los procesos de OneDrive se cerrarán.\n" +
                "• Los archivos de tu carpeta OneDrive se moverán a tus carpetas locales personales.\n" +
                "• Se eliminará el acceso de OneDrive del panel lateral del Explorador.\n\n" +
                "Esta acción libera recursos y detiene la sincronización de fondo.",
                "Desinstalar OneDrive", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            _busy = true;
            MaintenanceStatus = "Desinstalando Microsoft OneDrive...";
            S.Notify("Desinstalando OneDrive y limpiando residuos...");

            try
            {
                bool ok = await S.Optimizer.Debloater.UninstallOneDriveAsync(msg => MaintenanceStatus = msg);
                if (ok)
                {
                    S.Notify("OneDrive ha sido desinstalado correctamente.");
                    S.Log("OneDrive desinstalado", "Procesos y accesos de OneDrive eliminados", "OneDrive", "Removido", "\uE74D", "Accent");
                    S.Refresh();
                }
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task DebloatEdgeAsync(object param)
        {
            _busy = true;
            MaintenanceStatus = "Aplicando Debloat de Microsoft Edge...";
            S.Notify("Desactivando compras, telemetría y ejecución en segundo plano de Edge...");

            try
            {
                bool ok = await S.Optimizer.Debloater.DebloatEdgeAsync();
                if (ok)
                {
                    MaintenanceStatus = "Microsoft Edge optimizado con éxito.";
                    S.Notify("Edge optimizado (Compras, Copilot y Telemetría bloqueados).");
                    S.Log("Debloat Edge", "Directivas de privacidad y segundo plano aplicadas", "Edge", "Optimizado", "\uE774", "Accent");
                }
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task DebloatBraveAsync(object param)
        {
            _busy = true;
            MaintenanceStatus = "Aplicando Debloat de Brave Browser...";
            try
            {
                bool ok = await S.Optimizer.Debloater.DebloatBraveAsync();
                if (ok)
                {
                    MaintenanceStatus = "Brave Browser optimizado (Rewards, Wallet y Leo AI desactivados).";
                    S.Notify("Brave Browser debloated correctamente.");
                    S.Log("Debloat Brave", "Rewards y Wallet desactivados", "Brave", "Optimizado", "\uE774", "Accent");
                }
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task RunSfcAsync(object param)
        {
            _busy = true;
            MaintenanceStatus = "Ejecutando sfc /scannow... Por favor espera.";
            S.Notify("Comprobando integridad de archivos de sistema con SFC...");

            try
            {
                var (ok, output) = await S.Optimizer.Debloater.RunSfcScanAsync(msg => MaintenanceStatus = msg);
                MaintenanceStatus = ok ? "Comprobación SFC finalizada: Archivos del sistema íntegros o reparados." : "Comprobación SFC finalizada.";
                S.Notify("Comprobación SFC /scannow completada.");
                S.Log("Comprobación SFC", "sfc /scannow ejecutado", "Sistema", ok ? "Exitoso" : "Aviso", "\uE930", "Accent");
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task RunDismAsync(object param)
        {
            _busy = true;
            MaintenanceStatus = "Ejecutando DISM /RestoreHealth... Por favor espera.";
            S.Notify("Reparando almacén de componentes de Windows con DISM...");

            try
            {
                var (ok, output) = await S.Optimizer.Debloater.RunDismRepairAsync(msg => MaintenanceStatus = msg);
                MaintenanceStatus = ok ? "Reparación DISM finalizada: Almacén de componentes saludable." : "Reparación DISM finalizada.";
                S.Notify("Reparación DISM completada.");
                S.Log("Reparación DISM", "DISM /RestoreHealth ejecutado", "Almacén", ok ? "Exitoso" : "Aviso", "\uE930", "Accent");
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task ResetNetworkAsync(object param)
        {
            var confirm = MessageBox.Show(
                "¿Deseas restablecer la pila de red del equipo?\n\n" +
                "• Se reiniciarán Winsock y los protocolos TCP/IP.\n" +
                "• Se vaciará la caché DNS.\n" +
                "• Los adaptadores de red se renovarán.",
                "Restablecer Red", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            _busy = true;
            MaintenanceStatus = "Restableciendo pila de red y adaptadores...";
            try
            {
                bool ok = await S.Optimizer.Debloater.ResetNetworkStackAsync();
                if (ok)
                {
                    MaintenanceStatus = "Pila de red restablecida correctamente.";
                    S.Notify("Pila de red y DNS restablecidos con éxito.");
                    S.Log("Reseteo de Red", "Winsock, TCP/IP y DNS restablecidos", "Red", "Exitoso", "\uE968", "Accent");
                }
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task RunCleanmgrAsync(object param)
        {
            _busy = true;
            MaintenanceStatus = "Ejecutando Liberador de espacio en disco (cleanmgr)...";
            try
            {
                bool ok = await S.Optimizer.Debloater.RunCleanmgrAsync();
                if (ok)
                {
                    MaintenanceStatus = "Liberador de espacio en disco ejecutado.";
                    S.Notify("Cleanmgr finalizado.");
                    S.Log("Cleanmgr", "Liberador de espacio en disco ejecutado", "Disco", "Exitoso", "\uE74D", "Accent");
                    S.Refresh();
                }
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }
    }
}
