using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M3_SmartSvcHost;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class BackupViewModel : ViewModelBase
    {
        private bool _busy;
        private int _progress;
        private string _busyText = "";

        public AppSession S { get { return AppSession.Instance; } }
        public ObservableCollection<RestorePoint> Points { get { return S.RestorePoints; } }
        public ICommand CreateCommand { get; private set; }
        public ICommand RestoreCommand { get; private set; }
        public ICommand ContinueCommand { get; private set; }

        public BackupViewModel()
        {
            CreateCommand = new AsyncRelayCommand(CreateAsync, p => !_busy);
            RestoreCommand = new AsyncRelayCommand(RestoreAsync, p => !_busy);
            ContinueCommand = new RelayCommand(p => S.RequestNavigate("ai"), p => S.BackupDone);

            S.RestorePoints.CollectionChanged += (s, e) => Refresh();
            S.PropertyChanged += (s, e) => Refresh();
        }

        public bool IsBusy { get { return _busy; } private set { SetProperty(ref _busy, value); OnPropertyChanged("CreateButtonText"); OnPropertyChanged("CreateButtonIcon"); } }
        public int ProgressValue { get { return _progress; } private set { SetProperty(ref _progress, value); } }
        public string BusyText { get { return _busyText; } private set { SetProperty(ref _busyText, value); } }
        public string CreateButtonText { get { return _busy ? "Creando punto de restauración... (puede tardar)" : "Crear Punto de Restauración Ahora"; } }
        public string CreateButtonIcon { get { return _busy ? "\uE72C" : "\uE74E"; } }
        public bool HasNoPoints { get { return Points.Count == 0; } }
        public string CountText { get { return Points.Count + (Points.Count == 1 ? " punto registrado" : " puntos registrados"); } }
        public string SpaceText { get { return Points.Count == 0 ? "0 MB" : "~" + (Points.Count * 180) + " MB (estimación)"; } }
        public string ShieldText { get { return S.IsProtected ? "Protección Activa" : "Sin respaldo"; } }
        public string ProtectionPill { get { return S.IsProtected ? "Protegido: respaldo verificado" : "Bloqueado: falta el respaldo"; } }
        public string LastBackupText
        {
            get
            {
                if (Points.Count == 0) return "No se registra ningún punto en esta sesión.";
                var mins = (int)(DateTime.Now - Points[0].Created).TotalMinutes;
                return mins < 1 ? "Último punto generado hace un momento." : "Último punto generado hace " + mins + " min.";
            }
        }
        public string ContinueHint { get { return S.BackupDone ? "Respaldo listo. Ya puedes continuar con Privacidad e IA." : "Crea primero un punto de restauración para habilitar el resto de las herramientas."; } }

        private void Refresh() { OnPropertyChanged(string.Empty); }

        private async System.Threading.Tasks.Task CreateAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Para crear un Punto de Restauración del sistema se requieren privilegios de Administrador (UAC).\n\n¿Deseas reiniciar OPTIRIUM con permisos de Administrador?",
                    "Permisos Requeridos (UAC)", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            IsBusy = true;
            ProgressValue = 5;
            var started = DateTime.Now;
            BusyText = "Preparando la protección del sistema...";

            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            timer.Tick += (s, e) =>
            {
                var el = DateTime.Now - started;
                // Progreso asintótico: siempre avanza, pero nunca llega a 100% hasta que Windows termine de verdad.
                int target = 5 + (int)(88 * (1 - Math.Exp(-el.TotalSeconds / 120.0)));
                if (target > ProgressValue) ProgressValue = target;
                string t = string.Format("{0:00}:{1:00}", (int)el.TotalMinutes, el.Seconds);
                string fase = el.TotalSeconds < 15 ? "Preparando la protección del sistema..." : "Windows está creando el punto de restauración...";
                string aviso = el.TotalSeconds >= 45 ? " En discos duros (HDD) puede tardar varios minutos. No cierres OPTIRIUM." : "";
                BusyText = fase + " (" + t + ")" + aviso;
            };
            timer.Start();

            try
            {
                var prog = new Progress<int>(v =>
                {
                    if (v > ProgressValue) ProgressValue = v;
                });
                var point = await S.Optimizer.CreateRestorePointAsync(prog);
                SmartSvcHostService.EnsureOriginalBaselineRecorded();
                timer.Stop();
                ProgressValue = 100;
                BusyText = "¡Punto de restauración generado con éxito!";

                foreach (var old in S.RestorePoints) old.IsNew = false;
                S.RestorePoints.Insert(0, point);
                S.BackupDone = true;
                S.Log("Punto de restauración generado", "Punto de restauración de Windows creado antes de optimizar.", null, "Protegido", "\uE930", "Green");
                S.Notify("Punto de restauración creado. Ya puedes continuar con Privacidad e IA.");
            }
            catch (Exception ex)
            {
                timer.Stop();
                MessageBox.Show("No se pudo crear el punto de restauración:\n\n" + ex.Message +
                    "\n\nVerifica que la protección del sistema esté habilitada en el disco C:\\ de Windows.\nSi tu disco es HDD y está ocupado, cierra otros programas y vuelve a intentarlo.",
                    "No se pudo crear el respaldo", MessageBoxButton.OK, MessageBoxImage.Warning);
                S.Notify("No se pudo crear el respaldo. Revisa la protección del sistema.");
            }
            finally
            {
                timer.Stop();
                IsBusy = false;
                BusyText = "";
            }
        }

        private async System.Threading.Tasks.Task RestoreAsync(object p)
        {
            var point = p as RestorePoint;
            if (point == null) return;
            var r = MessageBox.Show("Se iniciará el Asistente nativo de Restauración de Windows (rstrui.exe) para volver al punto:\n\n" + point.Name + "\n\nLos archivos de usuario en C:\\Users no se modificarán. ¿Deseas continuar?",
                "Restauración de Sistema", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            IsBusy = true;
            ProgressValue = 0;
            BusyText = "Iniciando recuperación del sistema...";
            try
            {
                await S.Optimizer.RestoreAsync(point, new Progress<int>(v => ProgressValue = v));
                S.Log("Restauración iniciada", point.Name, null, "Restaurado", "\uE7A7", "Accent");
                S.Notify("Asistente oficial de restauración iniciado.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al iniciar restauración:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
                BusyText = "";
            }
        }
    }
}
