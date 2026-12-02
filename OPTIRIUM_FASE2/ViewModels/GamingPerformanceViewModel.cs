using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M4_GamingPerformance;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class GamingPerformanceViewModel : ViewModelBase
    {
        private bool _busy;
        public AppSession S => AppSession.Instance;

        private bool _isUltimatePowerPlanActive;
        private bool _isHagsEnabled;
        private bool _isGameModeEnabled;
        private bool _isWindowedOptimizationsEnabled;
        private bool _isMpoDisabled;
        private bool _isMouseDelayOptimized;
        private bool _isMenuShowDelayOptimized;
        private bool _isStartupDelayOptimized;
        private bool _isDefenderCpuLimited;
        private bool _isNetworkThrottlingDisabled;
        private bool _isNagleDisabled;
        private bool _isSysMainDisabled;
        private bool _isHibernationDisabled;
        private bool _isVbsDisabled;
        private bool _isDevicePowerSavingDisabled;
        private bool _isPowerThrottlingDisabled;
        private bool _isNtfsLastAccessDisabled;
        private bool _isDeveloperDefenderExclusionsEnabled;
        private bool _isLowLatencyModeEnabled;
        private bool _isSystemDriveSsd = true;
        private string _systemDriveType = "SSD";

        private bool _isBenchmarkingDns;
        private string _benchmarkStatusText = "Listo para medir latencia de servidores DNS.";

        private string _currentDns = "Automático (DHCP)";
        private string _selectedDns = "Cloudflare";

        public bool IsLockedBySafeGuard => !S.IsProtected;

        public bool IsDevicePowerSavingDisabled
        {
            get => _isDevicePowerSavingDisabled;
            set { if (SetProperty(ref _isDevicePowerSavingDisabled, value)) _ = ToggleDevicePowerSavingAsync(value); }
        }

        public bool IsPowerThrottlingDisabled
        {
            get => _isPowerThrottlingDisabled;
            set { if (SetProperty(ref _isPowerThrottlingDisabled, value)) _ = TogglePowerThrottlingAsync(value); }
        }

        public bool IsBenchmarkingDns
        {
            get => _isBenchmarkingDns;
            set { SetProperty(ref _isBenchmarkingDns, value); OnPropertyChanged(nameof(BenchmarkButtonText)); }
        }

        public string BenchmarkStatusText
        {
            get => _benchmarkStatusText;
            set => SetProperty(ref _benchmarkStatusText, value);
        }

        public string BenchmarkButtonText => _isBenchmarkingDns ? "Midiendo..." : "Medir Latencia (Ping)";

        public bool IsUltimatePowerPlanActive
        {
            get => _isUltimatePowerPlanActive;
            set { if (SetProperty(ref _isUltimatePowerPlanActive, value)) _ = ToggleUltimatePowerPlanAsync(value); }
        }

        public bool IsHagsEnabled
        {
            get => _isHagsEnabled;
            set { if (SetProperty(ref _isHagsEnabled, value)) _ = ToggleHagsAsync(value); }
        }

        public bool IsGameModeEnabled
        {
            get => _isGameModeEnabled;
            set { if (SetProperty(ref _isGameModeEnabled, value)) _ = ToggleGameModeAsync(value); }
        }

        public bool IsWindowedOptimizationsEnabled
        {
            get => _isWindowedOptimizationsEnabled;
            set { if (SetProperty(ref _isWindowedOptimizationsEnabled, value)) _ = ToggleWindowedOptimizationsAsync(value); }
        }

        public bool IsMpoDisabled
        {
            get => _isMpoDisabled;
            set { if (SetProperty(ref _isMpoDisabled, value)) _ = ToggleMpoAsync(value); }
        }

        public bool IsMouseDelayOptimized
        {
            get => _isMouseDelayOptimized;
            set { if (SetProperty(ref _isMouseDelayOptimized, value)) _ = ToggleMouseDelayAsync(value); }
        }

        public bool IsMenuShowDelayOptimized
        {
            get => _isMenuShowDelayOptimized;
            set { if (SetProperty(ref _isMenuShowDelayOptimized, value)) _ = ToggleMenuShowDelayAsync(value); }
        }

        public bool IsStartupDelayOptimized
        {
            get => _isStartupDelayOptimized;
            set { if (SetProperty(ref _isStartupDelayOptimized, value)) _ = ToggleStartupDelayAsync(value); }
        }

        public bool IsDefenderCpuLimited
        {
            get => _isDefenderCpuLimited;
            set { if (SetProperty(ref _isDefenderCpuLimited, value)) _ = ToggleDefenderCpuAsync(value); }
        }

        public bool IsNetworkThrottlingDisabled
        {
            get => _isNetworkThrottlingDisabled;
            set { if (SetProperty(ref _isNetworkThrottlingDisabled, value)) _ = ToggleNetworkThrottlingAsync(value); }
        }

        public bool IsNagleDisabled
        {
            get => _isNagleDisabled;
            set { if (SetProperty(ref _isNagleDisabled, value)) _ = ToggleNagleAsync(value); }
        }

        public bool IsSysMainDisabled
        {
            get => _isSysMainDisabled;
            set { if (SetProperty(ref _isSysMainDisabled, value)) _ = ToggleSysMainAsync(value); }
        }

        public bool IsHibernationDisabled
        {
            get => _isHibernationDisabled;
            set { if (SetProperty(ref _isHibernationDisabled, value)) _ = ToggleHibernationAsync(value); }
        }

        public bool IsVbsDisabled
        {
            get => _isVbsDisabled;
            set { if (SetProperty(ref _isVbsDisabled, value)) _ = ToggleVbsAsync(value); }
        }

        public bool IsNtfsLastAccessDisabled
        {
            get => _isNtfsLastAccessDisabled;
            set { if (SetProperty(ref _isNtfsLastAccessDisabled, value)) _ = ToggleNtfsLastAccessAsync(value); }
        }

        public bool IsDeveloperDefenderExclusionsEnabled
        {
            get => _isDeveloperDefenderExclusionsEnabled;
            set { if (SetProperty(ref _isDeveloperDefenderExclusionsEnabled, value)) _ = ToggleDeveloperDefenderExclusionsAsync(value); }
        }

        public bool IsLowLatencyModeEnabled
        {
            get => _isLowLatencyModeEnabled;
            set { if (SetProperty(ref _isLowLatencyModeEnabled, value)) _ = ToggleLowLatencyModeAsync(value); }
        }

        public bool IsSystemDriveSsd
        {
            get => _isSystemDriveSsd;
            set { if (SetProperty(ref _isSystemDriveSsd, value)) { OnPropertyChanged(nameof(DriveTypeText)); OnPropertyChanged(nameof(SysMainDescription)); } }
        }

        public string SystemDriveType
        {
            get => _systemDriveType;
            set { if (SetProperty(ref _systemDriveType, value)) { OnPropertyChanged(nameof(DriveTypeText)); OnPropertyChanged(nameof(SysMainDescription)); } }
        }

        public string DriveTypeText => IsSystemDriveSsd ? "SSD (Estado Sólido)" : "HDD (Disco Mecánico)";

        public string SysMainDescription => IsSystemDriveSsd
            ? "Recomendado en unidades SSD NVMe/SATA: elimina lecturas y escrituras continuas de fondo sin impacto negativo."
            : "EN DISCOS MECÁNICOS (HDD): SysMain y Prefetch deben permanecer ACTIVOS para evitar lentitud extrema en el plato magnético.";

        public string CurrentDns
        {
            get => _currentDns;
            set => SetProperty(ref _currentDns, value);
        }

        public string SelectedDns
        {
            get => _selectedDns;
            set => SetProperty(ref _selectedDns, value);
        }

        public ObservableCollection<string> DnsProviders { get; } = new ObservableCollection<string>
        {
            "Cloudflare",
            "Google",
            "Quad9",
            "AdGuard",
            "OpenDNS",
            "DHCP"
        };

        public ICommand ApplyDnsCommand { get; }
        public ICommand BenchmarkDnsCommand { get; }
        public ICommand ApplyAllRecommendedCommand { get; }
        public ICommand GoToSafeGuardCommand { get; }

        public GamingPerformanceViewModel()
        {
            ApplyDnsCommand = new AsyncRelayCommand(ApplyDnsAsync, p => !_busy);
            BenchmarkDnsCommand = new AsyncRelayCommand(BenchmarkDnsAsync, p => !_busy && !_isBenchmarkingDns);
            ApplyAllRecommendedCommand = new AsyncRelayCommand(ApplyAllRecommendedAsync, p => !_busy && !IsLockedBySafeGuard);
            GoToSafeGuardCommand = new RelayCommand(p => S.RequestNavigate("backup"));

            S.PropertyChanged += (s, e) => OnPropertyChanged(nameof(IsLockedBySafeGuard));
            RefreshStatusAsync();
        }

        public async void RefreshStatusAsync()
        {
            try
            {
                var st = await S.Optimizer.Gaming.GetStatusAsync();
                _isUltimatePowerPlanActive = st.IsUltimatePowerPlanActive;
                _isHagsEnabled = st.IsHagsEnabled;
                _isGameModeEnabled = st.IsGameModeEnabled;
                _isWindowedOptimizationsEnabled = st.IsWindowedOptimizationsEnabled;
                _isMpoDisabled = st.IsMpoDisabled;
                _isMouseDelayOptimized = st.IsMouseDelayOptimized;
                _isMenuShowDelayOptimized = st.IsMenuShowDelayOptimized;
                _isStartupDelayOptimized = st.IsStartupDelayOptimized;
                _isDefenderCpuLimited = st.IsDefenderCpuLimited;
                _isNetworkThrottlingDisabled = st.IsNetworkThrottlingDisabled;
                _isNagleDisabled = st.IsNagleDisabled;
                _isSysMainDisabled = st.IsSysMainDisabled;
                _isHibernationDisabled = st.IsHibernationDisabled;
                _isVbsDisabled = st.IsVbsDisabled;
                _isDevicePowerSavingDisabled = st.IsDevicePowerSavingDisabled;
                _isPowerThrottlingDisabled = st.IsPowerThrottlingDisabled;
                _isNtfsLastAccessDisabled = st.IsNtfsLastAccessDisabled;
                _isDeveloperDefenderExclusionsEnabled = st.IsDeveloperDefenderExclusionsEnabled;
                _isLowLatencyModeEnabled = st.IsLowLatencyModeEnabled;
                _isSystemDriveSsd = st.IsSystemDriveSsd;
                _systemDriveType = st.SystemDriveType;
                CurrentDns = st.CurrentDnsProvider;

                OnPropertyChanged(string.Empty);
            }
            catch { }
        }

        private async Task ToggleUltimatePowerPlanAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetUltimatePerformancePowerPlanAsync(enable);
                S.Notify("Plan de energía " + (enable ? "Ultimate Performance activado" : "Equilibrado activado"));
                S.Refresh();
            }
            finally { _busy = false; }
        }

        private async Task ToggleHagsAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetHagsEnabledAsync(enable);
                S.Notify("HAGS (GPU Scheduling) " + (enable ? "activado (reinicia para aplicar)" : "desactivado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleGameModeAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetGameModeEnabledAsync(enable);
                S.Notify("Modo Juego " + (enable ? "activado" : "desactivado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleWindowedOptimizationsAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetWindowedOptimizationsEnabledAsync(enable);
                S.Notify("Optimizaciones de juegos en ventana " + (enable ? "activadas" : "desactivadas"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleMpoAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetMpoDisabledAsync(disable);
                S.Notify("MPO Fix (Multiplane Overlay) " + (disable ? "aplicado (anti-stuttering)" : "restaurado a fábrica"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleMouseDelayAsync(bool optimize)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetMouseDelayOptimizedAsync(optimize);
                S.Notify("Latencia y precisión del ratón " + (optimize ? "optimizados (10ms, Raw input)" : "restaurados"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleMenuShowDelayAsync(bool optimize)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetMenuShowDelayOptimizedAsync(optimize);
                S.Notify("Retardo de menús " + (optimize ? "fijado en 0 ms" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleStartupDelayAsync(bool optimize)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetStartupDelayOptimizedAsync(optimize);
                S.Notify("Retraso de arranque de apps " + (optimize ? "eliminado (0 ms)" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleDefenderCpuAsync(bool limit)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetDefenderCpuLimitedAsync(limit);
                S.Notify("Límite de CPU de Windows Defender " + (limit ? "fijado al 25% (evita picos)" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleNetworkThrottlingAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetNetworkThrottlingDisabledAsync(disable);
                S.Notify("Throttling de red para juegos " + (disable ? "desactivado" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleNagleAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetNagleAlgorithmDisabledAsync(disable);
                S.Notify("Algoritmo de Nagle (Ping reducido) " + (disable ? "desactivado" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleSysMainAsync(bool disable)
        {
            if (_busy) return;

            if (disable && !_isSystemDriveSsd)
            {
                var ask = MessageBox.Show(
                    "ADVERTENCIA — DISCO MECÁNICO (HDD) DETECTADO:\n\n" +
                    "En discos magnéticos (HDD), el servicio SysMain (Superfetch) y Prefetch organizan los bloques de lectura en los platos giratorios.\n\n" +
                    "Desactivarlo aumentará drásticamente el tiempo de arranque y la lentitud al abrir aplicaciones.\n\n" +
                    "¿Deseas desactivarlo de todos modos?",
                    "Aviso de Rendimiento para HDD", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (ask != MessageBoxResult.Yes)
                {
                    _isSysMainDisabled = false;
                    OnPropertyChanged(nameof(IsSysMainDisabled));
                    return;
                }
            }

            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetSysMainDisabledAsync(disable, force: true);
                S.Notify("SysMain " + (disable ? "deshabilitado" : "activado"));
                S.Refresh();
            }
            finally { _busy = false; }
        }

        private async Task ToggleNtfsLastAccessAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetNtfsLastAccessDisabledAsync(disable);
                S.Notify("Registro de último acceso NTFS " + (disable ? "desactivado (menos escrituras en disco)" : "restaurado"));
                S.Refresh();
            }
            finally { _busy = false; }
        }

        private async Task ToggleDeveloperDefenderExclusionsAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetDeveloperDefenderExclusionsAsync(enable);
                S.Notify("Exclusiones de Defender " + (enable ? "activadas (Máquinas Virtuales)" : "removidas"));
                S.Refresh();
            }
            finally { _busy = false; }
        }

        private async Task ToggleLowLatencyModeAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetLowLatencyModeEnabledAsync(enable);
                S.Notify("Modo Ultra-Baja Latencia de Windows " + (enable ? "activado (Temporizador Kernel a 1ms)" : "restaurado"));
                S.Refresh();
            }
            finally { _busy = false; }
        }

        private async Task ToggleHibernationAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetHibernationDisabledAsync(disable);
                S.Notify("Hibernación e Inicio Rápido " + (disable ? "desactivados (espacio liberado)" : "restaurados"));
                S.Refresh();
            }
            finally { _busy = false; }
        }

        private async Task ToggleVbsAsync(bool disable)
        {
            if (_busy) return;

            if (disable)
            {
                var ask = MessageBox.Show(
                    "ADVERTENCIA DE SEGURIDAD (VBS / HVCI):\n\n" +
                    "Desactivar la Seguridad Basada en Virtualización (VBS) y la Integridad de Memoria (HVCI) reduce el aislamiento del hipervisor de Windows a cambio de ganar entre 5% y 15% de FPS en juegos.\n\n" +
                    "¿Deseas continuar y desactivar VBS?",
                    "Seguridad del Sistema - VBS / HVCI", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (ask != MessageBoxResult.Yes)
                {
                    _isVbsDisabled = false;
                    OnPropertyChanged(nameof(IsVbsDisabled));
                    return;
                }
            }

            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetVbsDisabledAsync(disable);
                S.Notify("VBS e Integridad de Memoria " + (disable ? "desactivados (FPS máximo, reinicia para aplicar)" : "activados"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleDevicePowerSavingAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetDevicePowerSavingDisabledAsync(disable);
                S.Notify("Suspensión de dispositivos (USB/PCIe ASPM) " + (disable ? "desactivada (Cero latencia)" : "restaurada"));
            }
            finally { _busy = false; }
        }

        private async Task TogglePowerThrottlingAsync(bool disable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Gaming.SetPowerThrottlingDisabledAsync(disable);
                S.Notify("CPU Power Throttling " + (disable ? "desactivado (Frecuencia completa)" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task BenchmarkDnsAsync(object p)
        {
            if (IsBenchmarkingDns) return;
            IsBenchmarkingDns = true;
            BenchmarkStatusText = "Midiendo latencia TCP (puerto 53) en paralelo...";
            try
            {
                var list = await S.Optimizer.Gaming.BenchmarkDnsProvidersAsync();

                var fastest = list.FirstOrDefault(x => x.Success);
                if (fastest != null)
                {
                    BenchmarkStatusText = string.Format("Servidor más rápido: {0} ({1} ms)", fastest.Name, fastest.LatencyMs);
                    if (DnsProviders.Contains(fastest.Name))
                    {
                        SelectedDns = fastest.Name;
                    }
                }
                else
                {
                    BenchmarkStatusText = "No se obtuvo respuesta de los servidores probados.";
                }
            }
            catch (Exception ex)
            {
                BenchmarkStatusText = "Error al medir latencia: " + ex.Message;
            }
            finally
            {
                IsBenchmarkingDns = false;
            }
        }

        private async Task ApplyDnsAsync(object param)
        {
            _busy = true;
            S.Notify("Configurando servidor DNS a " + SelectedDns + "...");
            try
            {
                bool ok = await S.Optimizer.Gaming.SetDnsProviderAsync(SelectedDns);
                if (ok)
                {
                    CurrentDns = SelectedDns;
                    S.Notify("DNS actualizado con éxito a " + SelectedDns + ".");
                    S.Log("DNS Actualizado", "Servidor DNS configurado a " + SelectedDns, "Red", "Exitoso", "\uE968", "Accent");
                }
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task ApplyAllRecommendedAsync(object param)
        {
            string diskNote = IsSystemDriveSsd
                ? "• Optimización de SysMain (SSD detectado: desactivado para ahorrar escrituras)"
                : "• Protección de SysMain (HDD detectado: SysMain y Prefetch se mantienen ACTIVOS)";

            var confirm = MessageBox.Show(
                "¿Deseas aplicar el perfil completo de Máximo Rendimiento y Hardware?\n\n" +
                "• Plan de energía Ultimate Performance\n" +
                "• MPO Fix (Eliminación de parpadeos y micro-stuttering de GPU)\n" +
                "• Reducción de latencia de ratón (10 ms) y menús (0 ms)\n" +
                "• Desactivación de estrangulamiento de red y algoritmo de Nagle (Ping bajo)\n" +
                "• Cero latencia en dispositivos (Suspensión selectiva USB y PCIe ASPM desactivadas)\n" +
                "• Desactivación de CPU Power Throttling\n" +
                "• Modo Ultra-Baja Latencia (Temporizador Kernel a 1ms y prioridad CPU al primer plano)\n" +
                "• Límite de CPU de Windows Defender al 25%\n" +
                "• Optimización de E/S en disco (Registro de último acceso NTFS deshabilitado)\n" +
                diskNote,
                "Aplicar Modo Rendimiento Recomendado", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            _busy = true;
            S.Notify("Aplicando optimizaciones completas de Rendimiento y Hardware...");

            try
            {
                await S.Optimizer.Gaming.SetUltimatePerformancePowerPlanAsync(true);
                await S.Optimizer.Gaming.SetMpoDisabledAsync(true);
                await S.Optimizer.Gaming.SetMouseDelayOptimizedAsync(true);
                await S.Optimizer.Gaming.SetMenuShowDelayOptimizedAsync(true);
                await S.Optimizer.Gaming.SetStartupDelayOptimizedAsync(true);
                await S.Optimizer.Gaming.SetDevicePowerSavingDisabledAsync(true);
                await S.Optimizer.Gaming.SetPowerThrottlingDisabledAsync(true);
                await S.Optimizer.Gaming.SetDefenderCpuLimitedAsync(true);
                await S.Optimizer.Gaming.SetNetworkThrottlingDisabledAsync(true);
                await S.Optimizer.Gaming.SetNagleAlgorithmDisabledAsync(true);
                await S.Optimizer.Gaming.SetWindowedOptimizationsEnabledAsync(true);
                await S.Optimizer.Gaming.SetNtfsLastAccessDisabledAsync(true);
                await S.Optimizer.Gaming.SetLowLatencyModeEnabledAsync(true);

                // Proteger discos mecánicos (HDD) manteniendo SysMain y Prefetch
                if (IsSystemDriveSsd)
                {
                    await S.Optimizer.Gaming.SetSysMainDisabledAsync(true);
                }
                else
                {
                    await S.Optimizer.Gaming.SetSysMainDisabledAsync(false);
                }

                RefreshStatusAsync();
                S.Notify("¡Perfil de Rendimiento aplicado! Se recomienda reiniciar para que el planificador tome efecto.");
                S.Log("Modo Rendimiento Aplicado", "Optimizaciones de hardware, latencia y disco aplicadas (Adaptativo)", "Rendimiento", "Exitoso", "\uE7FC", "Accent");
                S.Refresh();
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }
    }
}
