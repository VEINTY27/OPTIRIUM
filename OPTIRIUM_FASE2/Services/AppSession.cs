using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services.M0_SafeGuard;
using OPTIRIUM_FASE2.Services.M3_SmartSvcHost;

namespace OPTIRIUM_FASE2.Services
{
    /// <summary>
    /// Estado compartido de toda la aplicación: lecturas reales de RAM, progreso de los 4 pasos,
    /// puntos de respaldo, historial y avisos. Todas las pantallas leen de aquí.
    /// </summary>
    public sealed class AppSession : ViewModelBase
    {
        public static readonly AppSession Instance = new AppSession();
        public const string AppVersion = "2.1.0";

        public const int AiPotentialMb = 950;

        private readonly SystemInfoService _sys = new SystemInfoService();
        private DispatcherTimer _timer;
        private DispatcherTimer _toastTimer;

        public IOptimizerService Optimizer { get; set; }
        public ObservableCollection<RestorePoint> RestorePoints { get; private set; }
        public ObservableCollection<HistoryItem> History { get; private set; }
        public event Action<string> NavigateRequested;

        private double _totalMb = 4096, _usedMb = 3100;
        private int _processCount = 86;
        private int _svcHostProcessCount = 42;
        private long _cleanableTempBytes = 350 * 1024 * 1024;
        private bool _backupDone, _aiDone, _cleanDone, _memoryDone;
        private double _aiAppliedMb, _memoryAppliedMb;
        private string _toastText;
        private bool _toastVisible;

        private AppSession()
        {
            Optimizer = new WindowsOptimizerService();
            RestorePoints = new ObservableCollection<RestorePoint>();
            History = new ObservableCollection<HistoryItem>();

            // Conectar el logger de trazabilidad con la interfaz de usuario
            TraceLogger.LogAdded += OnTraceLogAdded;
            LoadInitialHistory();

            Refresh();
            StartMonitoring();

            // Cargar estado inicial real del sistema de forma asíncrona
            InitializeSystemStateAsync();
        }

        private async void InitializeSystemStateAsync()
        {
            try
            {
                // 1. Cargar puntos de restauración existentes
                var existingPoints = await Optimizer.SafeGuard.GetExistingRestorePointsAsync();
                foreach (var pt in existingPoints)
                {
                    RestorePoints.Add(pt);
                }

                // La sesión inicia en estado 'Bloqueado (Sin respaldo)'
                // requiriendo que el usuario cree explícitamente un punto de restauración previo antes de optimizar.
                _backupDone = false;

                // 2. Comprobar si la IA ya está pausada (requiere las directivas principales)
                var iaStatus = await Optimizer.IAPurge.GetCurrentStatusAsync();
                _aiDone = iaStatus.CopilotDisabled && iaStatus.TelemetryDisabled && iaStatus.WidgetsDisabled;
                if (_aiDone)
                {
                    int reclaimed = (iaStatus.CopilotDisabled ? 550 : 0) +
                                    (iaStatus.RecallDisabled ? 200 : 0) +
                                    (iaStatus.WidgetsDisabled ? 150 : 0) +
                                    (iaStatus.TelemetryDisabled ? 50 : 0);
                    _aiAppliedMb = reclaimed > 0 ? reclaimed : AiPotentialMb;
                }
                else
                {
                    _aiAppliedMb = 0;
                }

                // 3. Comprobar si SvcHost ya está optimizado
                var svcStatus = await Optimizer.SmartSvcHost.GetStatusAsync();
                _svcHostProcessCount = svcStatus.SvcHostProcessCount;
                _memoryDone = svcStatus.IsOptimized;
                _memoryAppliedMb = _memoryDone ? MemoryFreeMb : 0;

                RaiseAll();
            }
            catch { }
        }

        private void LoadInitialHistory()
        {
            try
            {
                var lines = TraceLogger.GetLastLines(40);
                for (int i = lines.Count - 1; i >= 0; i--)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("[")) continue;

                    string[] parts = line.Split(new[] { " | " }, StringSplitOptions.None);
                    if (parts.Length >= 5)
                    {
                        DateTime logTime = DateTime.Now;
                        string timePart = parts[0].Trim('[', ']', ' ');
                        if (!DateTime.TryParse(timePart, out logTime))
                        {
                            logTime = DateTime.Now;
                        }

                        string module = parts[1].Trim();
                        string action = parts[2].Trim();
                        string status = parts[4].Trim(); // ÉXITO o FALLO
                        string detail = parts.Length > 5 ? parts[5].Trim() : string.Empty;

                        bool isSuccess = status.IndexOf("ÉXITO", StringComparison.OrdinalIgnoreCase) >= 0;
                        string tone = !isSuccess ? "Danger" : (module == "M0" ? "Green" : (module == "M1" ? "Violet" : "Accent"));
                        string icon = module == "M0" ? "\uEA18" : (module == "M1" ? "\uE708" : (module == "M2" ? "\uE74D" : "\uE945"));

                        string friendlyBadge = GetFriendlyModuleName(module);
                        string desc = string.IsNullOrEmpty(detail) ? ("Área de " + friendlyBadge) : detail;

                        History.Add(new HistoryItem
                        {
                            Title = action,
                            Description = desc,
                            Badge = friendlyBadge,
                            Result = isSuccess ? "Aplicado" : "Aviso",
                            Icon = icon,
                            Tone = tone,
                            Time = logTime
                        });
                    }
                }
            }
            catch { }
        }

        private static string GetFriendlyModuleName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Sistema";
            switch (raw.Trim().ToUpperInvariant())
            {
                case "M0": return "Seguridad";
                case "M1": return "Privacidad";
                case "M2": return "Limpieza";
                case "M3": return "Memoria";
                case "M4": return "Rendimiento";
                case "M5": return "Personalizar";
                case "PROFILE": return "Perfil";
                case "APP": return "Sistema";
                default: return raw;
            }
        }

        private void OnTraceLogAdded(string module, string action, string prev, bool success, string detail)
        {
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                string tone = !success ? "Danger" : (module == "M0" ? "Green" : (module == "M1" ? "Violet" : "Accent"));
                string icon = module == "M0" ? "\uEA18" : (module == "M1" ? "\uE708" : (module == "M2" ? "\uE74D" : "\uE945"));

                History.Insert(0, new HistoryItem
                {
                    Title = action,
                    Description = string.IsNullOrWhiteSpace(detail) ? ("Previo: " + prev) : detail,
                    Badge = GetFriendlyModuleName(module),
                    Result = success ? "Completado" : "Aviso",
                    Icon = icon,
                    Tone = tone,
                    Time = DateTime.Now
                });
                OnPropertyChanged("HasHistory");
            });
        }

        // ---------- Lecturas reales ----------
        public void Refresh()
        {
            double t, u;
            _sys.ReadMemory(out t, out u);
            _totalMb = t; _usedMb = u;
            _processCount = _sys.ReadProcessCount();

            try
            {
                var procs = System.Diagnostics.Process.GetProcessesByName("svchost");
                _svcHostProcessCount = procs.Length;
                foreach (var p in procs) p.Dispose();
            }
            catch { }

            RaiseAll();
        }

        public void StartMonitoring()
        {
            if (_timer != null) return;
            // Intervalo de 5 segundos para reducir consumo de ciclos de CPU y lecturas de disco en equipos de bajos recursos (4 GB)
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _timer.Tick += (s, e) =>
            {
                double t, u;
                _sys.ReadMemory(out t, out u);
                _totalMb = t; _usedMb = u;
                _processCount = _sys.ReadProcessCount();

                try
                {
                    var procs = System.Diagnostics.Process.GetProcessesByName("svchost");
                    _svcHostProcessCount = procs.Length;
                    foreach (var p in procs) p.Dispose();
                }
                catch { }

                OnPropertyChanged("UsedPercent");
                OnPropertyChanged("RamPercent");
                OnPropertyChanged("UsedText");
                OnPropertyChanged("FreeText");
                OnPropertyChanged("ProcessCount");
                OnPropertyChanged("SvcHostProcessCount");
                OnPropertyChanged("StatusText");
                OnPropertyChanged("ProcessMemoryMb");
                OnPropertyChanged("ProcessMemoryText");
            };
            _timer.Start();
        }

        public void RaiseAll() { OnPropertyChanged(string.Empty); }

        public bool IsAdministrator
        {
            get { return Optimizer.SafeGuard.IsAdministrator(); }
        }

        // ---------- Memoria ----------
        public double TotalMb { get { return _totalMb; } }
        public double TotalGb { get { return _totalMb / 1024.0; } }
        public double UsedGb { get { return _usedMb / 1024.0; } }
        public double FreeGb { get { return (_totalMb - _usedMb) / 1024.0; } }
        public double UsedPercent { get { return Math.Round(_usedMb / _totalMb * 100.0); } }
        public double RamPercent { get { return UsedPercent; } }
        public int ProcessCount { get { return _processCount; } }
        public int SvcHostProcessCount { get { return _svcHostProcessCount; } }
        public string UsedText { get { return string.Format("{0:0.0} / {1:0.0} GB", UsedGb, TotalGb); } }
        public string FreeText { get { return string.Format("{0:0.0} GB libres actualmente", FreeGb); } }
        public bool IsSystemDriveSsd => SystemInfoService.IsSystemDriveSsd();
        public string SystemDriveType => SystemInfoService.GetSystemDriveType();
        public string HardwareText { get { return string.Format("{0:0.#} GB RAM detectados | Disco {1}", TotalGb, SystemDriveType); } }
        public string RamSizeText { get { return string.Format("{0:0.#} GB", TotalGb); } }

        public double ProcessMemoryMb
        {
            get
            {
                try
                {
                    using (var p = System.Diagnostics.Process.GetCurrentProcess())
                    {
                        return Math.Round(p.WorkingSet64 / (1024.0 * 1024.0), 1);
                    }
                }
                catch
                {
                    return 28.0;
                }
            }
        }

        public string ProcessMemoryText
        {
            get
            {
                return string.Format("Memoria de OPTIRIUM: {0:0.0} MB (Working Set)", ProcessMemoryMb);
            }
        }

        public string StatusText
        {
            get
            {
                if (EstimatedUsedPercent < 70) return "Carga de memoria normal";
                return EstimatedUsedPercent < 85 ? "Uso de memoria moderado" : "Alta saturación de memoria";
            }
        }

        public int CleanableDiskMb => (int)(_cleanableTempBytes / (1024 * 1024));

        public double ReclaimedMb { get { return _aiAppliedMb + _memoryAppliedMb; } }
        public double EstimatedUsedMb { get { return Math.Max(0, _usedMb - ReclaimedMb); } }
        public double EstimatedUsedPercent { get { return Math.Round(EstimatedUsedMb / _totalMb * 100.0); } }

        /// <summary>Muestra de "tareas" que se dibuja en el acelerador (máximo 96 casillas).</summary>
        public int TaskCount { get { return Math.Max(24, Math.Min(96, _svcHostProcessCount > 0 ? _svcHostProcessCount : _processCount)); } }
        public int GroupedCount { get { return (int)Math.Ceiling(TaskCount * 0.49); } }
        public int MemoryFreeMb { get { return (TaskCount - GroupedCount) * 15; } }

        // ---------- Pasos ----------
        public bool BackupDone { get { return _backupDone; } set { if (SetProperty(ref _backupDone, value)) { OnPropertyChanged("IsProtected"); RaiseAll(); } } }
        public bool IsProtected { get { return _backupDone; } set { BackupDone = value; } }
        public bool AiDone { get { return _aiDone; } set { if (SetProperty(ref _aiDone, value)) RaiseAll(); } }
        public bool CleanDone { get { return _cleanDone; } set { if (SetProperty(ref _cleanDone, value)) RaiseAll(); } }
        public bool MemoryDone { get { return _memoryDone; } set { if (SetProperty(ref _memoryDone, value)) RaiseAll(); } }
        public double AiAppliedMb { get { return _aiAppliedMb; } set { _aiAppliedMb = value; RaiseAll(); } }
        public double MemoryAppliedMb { get { return _memoryAppliedMb; } set { _memoryAppliedMb = value; RaiseAll(); } }

        public int CompletedSteps
        {
            get { return (_backupDone ? 1 : 0) + (_aiDone ? 1 : 0) + (_cleanDone ? 1 : 0) + (_memoryDone ? 1 : 0); }
        }
        public bool AllDone { get { return CompletedSteps == 4; } }

        public string NextStepKey
        {
            get
            {
                if (!_backupDone) return "backup";
                if (!_aiDone) return "ai";
                if (!_cleanDone) return "clean";
                if (!_memoryDone) return "memory";
                return "settings";
            }
        }

        // ---------- Historial, avisos y navegación ----------
        public void Log(string title, string description, string badge, string result, string icon, string tone)
        {
            History.Insert(0, new HistoryItem
            {
                Title = title, Description = description, Badge = badge, Result = result,
                Icon = icon, Tone = tone, Time = DateTime.Now
            });
            OnPropertyChanged("HasHistory");
        }
        public bool HasHistory { get { return History.Count > 0; } }

        public void Notify(string message)
        {
            ToastText = message;
            ToastVisible = true;
            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
                _toastTimer.Tick += (s, e) => { _toastTimer.Stop(); ToastVisible = false; };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }
        public string ToastText { get { return _toastText; } private set { SetProperty(ref _toastText, value); } }
        public bool ToastVisible { get { return _toastVisible; } private set { SetProperty(ref _toastVisible, value); } }

        public void RequestNavigate(string key)
        {
            var h = NavigateRequested;
            if (h != null) h(key);
        }

        /// <summary>Restaura exclusivamente los módulos reversibles (M1 y M3) sin alterar el estado de M0 (respaldo) ni M2 (debloater).</summary>
        public void ResetReversibleModules()
        {
            _aiDone = false;
            _memoryDone = false;
            _aiAppliedMb = 0;
            _memoryAppliedMb = 0;
            RaiseAll();
        }
    }
}
