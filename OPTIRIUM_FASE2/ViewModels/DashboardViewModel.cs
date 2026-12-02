using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class DashboardViewModel : ViewModelBase
    {
        private bool _scanning;
        private List<StepItem> _steps;
        private string _sig;

        public AppSession S { get { return AppSession.Instance; } }
        public ICommand StartGuidedCommand { get; private set; }
        public ICommand RescanCommand { get; private set; }

        public DashboardViewModel()
        {
            StartGuidedCommand = new RelayCommand(p => S.RequestNavigate(S.NextStepKey));
            RescanCommand = new AsyncRelayCommand(async p =>
            {
                _scanning = true;
                OnPropertyChanged("RescanText");
                S.Refresh();

                try
                {
                    var ia = await S.Optimizer.IAPurge.GetCurrentStatusAsync();
                    S.AiDone = ia.CopilotDisabled && ia.TelemetryDisabled && ia.WidgetsDisabled;
                    S.AiAppliedMb = S.AiDone ? AppSession.AiPotentialMb : 0;

                    var svc = await S.Optimizer.SmartSvcHost.GetStatusAsync();
                    S.MemoryDone = svc.IsOptimized;
                    S.MemoryAppliedMb = svc.IsOptimized ? S.MemoryFreeMb : 0;
                }
                catch { }

                await Task.Delay(300);
                _scanning = false;
                OnPropertyChanged("RescanText");
                S.Notify("Diagnóstico en vivo completado: hardware y directivas actualizadas.");
            });

            BuildSteps();
            S.PropertyChanged += (s, e) => { BuildSteps(); OnPropertyChanged(string.Empty); };
        }

        public string RescanText { get { return _scanning ? "Analizando..." : "Actualizar Diagnóstico"; } }
        public List<StepItem> Steps { get { return _steps; } }
        public double RamPercent { get { return S.UsedPercent; } }

        // ---- Texto del diagnóstico ----
        public string HeroPrefix { get { return S.AllDone ? "Sistema " : "Memoria física: "; } }
        public string HeroHighlight1 { get { return S.AllDone ? "optimizado" : string.Format("{0:0}% ({1})", S.UsedPercent, S.UsedText); } }
        public string HeroMiddle { get { return S.AllDone ? " y protegido" : " • " + S.FreeText + " libres"; } }
        public string HeroHighlight2 { get { return ""; } }
        public string HeroSuffix { get { return S.AllDone ? "." : "."; } }
        public string HeroBody
        {
            get
            {
                return S.AllDone
                    ? "Los servicios del sistema se encuentran agrupados y la telemetría en segundo plano inhabilitada. Tu equipo está optimizado y protegido."
                    : "Monitoreo en vivo de memoria RAM, instancias svchost.exe y archivos temporales en disco. Puedes optimizar cada componente con total reversibilidad.";
            }
        }
        public string Chip1Value { get { return S.MemoryDone ? "Optimizado" : S.SvcHostProcessCount + " svchost"; } }
        public string Chip2Value { get { return S.AiDone ? "Pausados" : "Activos"; } }
        public string Chip3Value { get { return S.CleanDone ? "Limpio" : S.CleanableDiskMb + " MB"; } }
        public string ProtectionTitle { get { return S.BackupDone ? "ESTADO PROTEGIDO" : "SIN PUNTO DE CONTROL"; } }
        public string ProtectionText { get { return S.BackupDone ? "Respaldo activo" : "Crear en Paso 1"; } }
        public string AiBadge { get { return S.AiDone ? "Servicios inactivos" : "Servicios en fondo"; } }
        public double AiBarPercent { get { return S.AiDone ? 100 : 60; } }
        public string AiAction { get { return S.AiDone ? "Optimizado" : "Pausar Servicios"; } }
        public string RamAction { get { return S.MemoryDone ? "RAM agrupada" : "Optimizar Memoria"; } }
        public string ProcessText { get { return S.ProcessCount + " Procesos"; } }
        public string ProcessBody { get { return "Se registran " + S.ProcessCount + " procesos activos en el sistema operativo, incluyendo instancias de svchost.exe y servicios de fondo."; } }
        public string StepsProgress { get { return S.CompletedSteps + " de 4 completados"; } }

        private void BuildSteps()
        {
            string sig = (S.BackupDone ? "1" : "0") + (S.AiDone ? "1" : "0") + (S.CleanDone ? "1" : "0") + (S.MemoryDone ? "1" : "0");
            if (sig == _sig) return;
            _sig = sig;
            var go = new RelayCommand(p =>
            {
                string target = (string)p;
                if (target != "backup" && !S.IsProtected)
                {
                    System.Windows.MessageBox.Show(
                        "BLOQUEO PREVENTIVO DE SEGURIDAD:\n\n" +
                        "Debe crear un Punto de Restauración en la vista de Respaldo antes de aplicar modificaciones al sistema.\n\n" +
                        "Esta restricción garantiza que siempre puedas volver atrás de forma inmediata.",
                        "Seguridad Requerida", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    S.Notify("Crea un punto de restauración previo para habilitar la optimización.");
                    S.RequestNavigate("backup");
                    return;
                }
                S.RequestNavigate(target);
            });
            bool[] done = { S.BackupDone, S.AiDone, S.CleanDone, S.MemoryDone };
            string[] keys = { "backup", "ai", "clean", "memory" };
            string[] titles = { "Copia de Seguridad del Sistema", "Telemetría y Asistentes en Segundo Plano", "Limpieza de Aplicaciones y Temporales", "Optimización de Memoria (SvcHost)" };
            string[] tags = { "SEGURIDAD", "PRIVACIDAD", "LIMPIEZA", "RENDIMIENTO" };
            string[] descs =
            {
                "Crea un punto de control para poder volver atrás en cualquier momento si lo deseas.",
                "Desactiva Copilot, noticias de MSN y telemetría que consumen recursos sin que los estés usando.",
                "Desinstala aplicaciones promocionales preinstaladas y purga cachés residuales del sistema.",
                "Reagrupa los servicios de Windows según tu memoria RAM para agilizar el equipo."
            };
            string[] buttons = { "Crear Respaldo", "Configurar Servicios", "Limpiar Espacio", "Optimizar Memoria" };

            bool currentAssigned = false;
            var list = new List<StepItem>();
            for (int i = 0; i < 4; i++)
            {
                bool isCurrent = !done[i] && !currentAssigned;
                if (isCurrent) currentAssigned = true;
                list.Add(new StepItem
                {
                    Number = i + 1,
                    IsDone = done[i],
                    IsCurrent = isCurrent,
                    Overline = "PASO " + (i + 1) + " · " + (done[i] ? "COMPLETADO" : tags[i]),
                    Title = titles[i],
                    Description = descs[i],
                    ButtonText = buttons[i],
                    PageKey = keys[i],
                    Command = go
                });
            }
            _steps = list;
        }
    }
}
