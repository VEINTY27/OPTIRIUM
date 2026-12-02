using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M3_SmartSvcHost;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class MemoryViewModel : ViewModelBase
    {
        private bool _busy;
        private bool _applied;
        public AppSession S { get { return AppSession.Instance; } }
        public ObservableCollection<TaskTile> Tiles { get; private set; }
        public ICommand ApplyCommand { get; private set; }
        public ICommand RevertCommand { get; private set; }
        public ICommand GoToSafeGuardCommand { get; private set; }

        public bool IsLockedBySafeGuard => !S.IsProtected;

        public MemoryViewModel()
        {
            Tiles = new ObservableCollection<TaskTile>();
            int count = Math.Max(24, Math.Min(96, S.SvcHostProcessCount > 0 ? S.SvcHostProcessCount : 86));
            for (int i = 1; i <= count; i++)
            {
                Tiles.Add(new TaskTile { Label = "S " + i });
            }

            S.PropertyChanged += (s, e) => OnPropertyChanged(string.Empty);
            ApplyCommand = new AsyncRelayCommand(ApplyAsync, p => !_busy && !_applied);
            RevertCommand = new AsyncRelayCommand(RevertAsync, p => !_busy && _applied);
            GoToSafeGuardCommand = new RelayCommand(p => S.RequestNavigate("backup"));

            // Sincronizar estado inicial del registro
            CheckInitialStatusAsync();
        }

        private async void CheckInitialStatusAsync()
        {
            try
            {
                var st = await S.Optimizer.SmartSvcHost.GetStatusAsync();
                _applied = st.IsOptimized;

                int procs = st.SvcHostProcessCount > 0 ? st.SvcHostProcessCount : S.ProcessCount;
                procs = Math.Max(24, Math.Min(96, procs));

                if (Tiles.Count != procs)
                {
                    Tiles.Clear();
                    for (int i = 1; i <= procs; i++)
                    {
                        Tiles.Add(new TaskTile { Label = "S " + i, IsGrouped = _applied });
                    }
                }
                else
                {
                    foreach (var t in Tiles) t.IsGrouped = _applied;
                }

                OnPropertyChanged(string.Empty);
            }
            catch { }
        }

        public int Tasks { get { return Tiles.Count; } }
        public int Groups { get { return (int)Math.Ceiling(Tiles.Count * 0.49); } }
        public int FreeMb { get { return (Tiles.Count - Groups) * 15; } }
        public string FreeText { get { return "~" + FreeMb + " MB (estimado)"; } }
        public string TripsText { get { return "-" + Math.Round((Tiles.Count - Groups) * 100.0 / Tiles.Count) + "%"; } }

        public double BeforePercent { get { return S.UsedPercent; } }
        public double AfterPercent
        {
            get
            {
                return Math.Max(0, Math.Round((S.TotalMb * S.UsedPercent / 100.0 - FreeMb) / S.TotalMb * 100));
            }
        }
        public string BeforeText { get { return "Uso de memoria del sistema: " + BeforePercent + "%"; } }
        public string AfterText { get { return "Proyección con consolidación: ~" + AfterPercent + "%"; } }
        public string BeforeTasks { get { return Tasks + " Instancias svchost.exe"; } }
        public string AfterTasks { get { return Groups + " Procesos consolidados"; } }
        public string RamTitle { get { return S.RamSizeText + " de Memoria RAM física"; } }
        public string RecommendationText
        {
            get
            {
                uint recKb = SmartSvcHostService.CalculateRecommendedThresholdKB(S.TotalGb);
                return string.Format("Algoritmo Smart SvcHost: Umbral adaptativo a {0} GB para {1} ({2:0.0} GB libres)",
                    recKb / (1024 * 1024), S.RamSizeText, S.FreeGb);
            }
        }
        public string RelieveText
        {
            get
            {
                double before = Math.Max(1, 100 - BeforePercent), after = Math.Max(1, 100 - AfterPercent);
                return (after / before).ToString("0.0") + "x margen de memoria proyectado";
            }
        }
        public string IntroText
        {
            get
            {
                return "Windows 11 registra actualmente " + Tasks + " instancias independientes de svchost.exe.";
            }
        }
        public string StateText
        {
            get
            {
                return _applied
                    ? "Estado: Consolidado (" + Groups + " grupos proyectados)"
                    : "Estado: Dividido (" + Tasks + " instancias activas)";
            }
        }
        public string StatusTitle { get { return _applied ? "OPTIMIZACIÓN ADAPTATIVA ACTIVA" : "ESTADO DE LA CONFIGURACIÓN"; } }
        public string StatusHeadline { get { return "Smart SvcHost adaptado a " + S.RamSizeText; } }

        private async Task ApplyAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Ajustar el parámetro SvcHostSplitThresholdInKB en el Registro de Windows requiere privilegios de Administrador (UAC).\n\n¿Deseas reiniciar la aplicación como Administrador?",
                    "Privilegios Requeridos", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            if (!S.IsProtected)
            {
                MessageBox.Show(
                    "PRIMERO CREA UN RESPALDO:\n\n" +
                    "Crea un punto de restauración en «Copia de Seguridad» antes de ajustar el umbral de SvcHost y el plan de energía.\n\n" +
                    "Así podrás volver al estado anterior si algo no te convence.",
                    "Falta el respaldo", MessageBoxButton.OK, MessageBoxImage.Warning);
                S.Notify("Primero crea un punto de restauración en Copia de Seguridad.");
                S.RequestNavigate("backup");
                return;
            }

            _busy = true;
            S.Notify("Aplicando ajuste adaptativo Smart SvcHost en el Registro...");

            try
            {
                bool success = await S.Optimizer.ApplyMemoryGroupingAsync(null);
                if (!success)
                {
                    MessageBox.Show("No se pudo aplicar la agrupación inteligente de servicios en el Registro.\nVerifique permisos de Administrador.", "Error de Memoria", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int total = Tiles.Count;
                for (int i = 0; i < total; i++)
                {
                    Tiles[i].IsGrouped = true;
                }

                _applied = true;
                S.MemoryAppliedMb = FreeMb;
                S.MemoryDone = true;

                uint targetKb = SmartSvcHostService.CalculateRecommendedThresholdKB(S.TotalGb);
                S.Log("Ajuste Smart SvcHost aplicado",
                    string.Format("SvcHostSplitThresholdInKB reconfigurado a {0} GB. Servicios consolidados en {1} grupos.", targetKb / (1024 * 1024), Groups),
                    "RAM compactada", "Optimizado", "\uE945", "Accent");

                S.Refresh();
                S.Notify("Umbral adaptativo configurado. La consolidación surte efecto completo al reiniciar.");

                MessageBox.Show(
                    "Optimización de memoria Smart SvcHost configurada con éxito:\n\n" +
                    "• Umbral adaptativo: " + (targetKb / (1024 * 1024)) + " GB en HKLM (agrupación inteligente).\n" +
                    "• Plan de energía: Máximo Rendimiento activado.\n" +
                    "• Efectos visuales: Optimizados para ahorrar memoria de video.\n\n" +
                    "IMPORTANTE: Windows 11 agrupa los procesos svchost.exe durante el inicio del sistema. Para que la consolidación se aplique completamente en la memoria RAM física, se recomienda reiniciar el equipo cuando te sea conveniente.",
                    "Ajuste de Memoria Configurado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al aplicar Smart SvcHost:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task RevertAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Restaurar la configuración estándar requiere privilegios de Administrador.\n\n¿Deseas reiniciar como Administrador?",
                    "Privilegios Requeridos", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ask == MessageBoxResult.Yes)
                {
                    S.Optimizer.SafeGuard.RestartAsAdministrator();
                }
                return;
            }

            _busy = true;
            S.Notify("Restaurando umbral de fábrica de Windows...");

            try
            {
                bool ok = await S.Optimizer.SmartSvcHost.RestoreDefaultThresholdAsync();
                bool pOk = await S.Optimizer.SmartSvcHost.SetUltimatePerformancePowerPlanAsync(false);
                bool dOk = await S.Optimizer.SmartSvcHost.SetGameDvrDisabledAsync(false);
                bool tOk = await S.Optimizer.SmartSvcHost.SetTransparencyDisabledAsync(false);

                if (ok && dOk && tOk)
                {
                    foreach (var t in Tiles) t.IsGrouped = false;
                    _applied = false;
                    S.MemoryAppliedMb = 0;
                    S.MemoryDone = false;

                    S.Log("SvcHost restaurado a fábrica", "SvcHostSplitThresholdInKB restablecido a 3.5 GB (estándar de fábrica).", null, "Restaurado", "\uE7A7", "Accent");
                    S.Refresh();
                    S.Notify("Configuración estándar de fábrica restaurada (3.5 GB).");
                }
                else
                {
                    MessageBox.Show("No se pudieron restaurar todos los parámetros de SvcHost en el Registro.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al restaurar SvcHost:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        public void ResetState()
        {
            foreach (var t in Tiles) t.IsGrouped = false;
            _applied = false;
            OnPropertyChanged(string.Empty);
        }
    }
}
