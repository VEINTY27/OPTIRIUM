using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Services;
using OPTIRIUM_FASE2.Services.M5_SystemCustomization;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class CustomizationViewModel : ViewModelBase
    {
        private bool _busy;
        public AppSession S => AppSession.Instance;

        private bool _isClassicContextMenuEnabled;
        private bool _isTaskbarEndTaskEnabled;
        private bool _isTakeOwnershipEnabled;
        private bool _isRecommendedSectionHidden;
        private bool _isTaskbarLeftAligned;
        private bool _isTaskbarButtonsUngrouped;
        private bool _isExplorerOpenThisPc;
        private bool _isHomeAndGalleryHidden;
        private bool _isFileExtensionsVisible;
        private bool _isHiddenFilesVisible;
        private bool _isCompactViewEnabled;
        private bool _isLongPathsEnabled;
        private bool _isShortcutSuffixRemoved;
        private bool _isDetailedBsodEnabled;
        private bool _isVerboseLogonEnabled;
        private bool _isUtcHwClockEnabled;

        public bool IsLockedBySafeGuard => !S.IsProtected;

        public bool IsClassicContextMenuEnabled
        {
            get => _isClassicContextMenuEnabled;
            set { if (SetProperty(ref _isClassicContextMenuEnabled, value)) _ = ToggleClassicContextMenuAsync(value); }
        }

        public bool IsTaskbarEndTaskEnabled
        {
            get => _isTaskbarEndTaskEnabled;
            set { if (SetProperty(ref _isTaskbarEndTaskEnabled, value)) _ = ToggleTaskbarEndTaskAsync(value); }
        }

        public bool IsTakeOwnershipEnabled
        {
            get => _isTakeOwnershipEnabled;
            set { if (SetProperty(ref _isTakeOwnershipEnabled, value)) _ = ToggleTakeOwnershipAsync(value); }
        }

        public bool IsRecommendedSectionHidden
        {
            get => _isRecommendedSectionHidden;
            set { if (SetProperty(ref _isRecommendedSectionHidden, value)) _ = ToggleRecommendedSectionAsync(value); }
        }

        public bool IsTaskbarLeftAligned
        {
            get => _isTaskbarLeftAligned;
            set { if (SetProperty(ref _isTaskbarLeftAligned, value)) _ = ToggleTaskbarAlignmentAsync(value); }
        }

        public bool IsTaskbarButtonsUngrouped
        {
            get => _isTaskbarButtonsUngrouped;
            set { if (SetProperty(ref _isTaskbarButtonsUngrouped, value)) _ = ToggleTaskbarButtonsUngroupedAsync(value); }
        }

        public bool IsExplorerOpenThisPc
        {
            get => _isExplorerOpenThisPc;
            set { if (SetProperty(ref _isExplorerOpenThisPc, value)) _ = ToggleExplorerOpenThisPcAsync(value); }
        }

        public bool IsHomeAndGalleryHidden
        {
            get => _isHomeAndGalleryHidden;
            set { if (SetProperty(ref _isHomeAndGalleryHidden, value)) _ = ToggleHomeAndGalleryAsync(value); }
        }

        public bool IsFileExtensionsVisible
        {
            get => _isFileExtensionsVisible;
            set { if (SetProperty(ref _isFileExtensionsVisible, value)) _ = ToggleFileExtensionsAsync(value); }
        }

        public bool IsHiddenFilesVisible
        {
            get => _isHiddenFilesVisible;
            set { if (SetProperty(ref _isHiddenFilesVisible, value)) _ = ToggleHiddenFilesAsync(value); }
        }

        public bool IsCompactViewEnabled
        {
            get => _isCompactViewEnabled;
            set { if (SetProperty(ref _isCompactViewEnabled, value)) _ = ToggleCompactViewAsync(value); }
        }

        public bool IsLongPathsEnabled
        {
            get => _isLongPathsEnabled;
            set { if (SetProperty(ref _isLongPathsEnabled, value)) _ = ToggleLongPathsAsync(value); }
        }

        public bool IsShortcutSuffixRemoved
        {
            get => _isShortcutSuffixRemoved;
            set { if (SetProperty(ref _isShortcutSuffixRemoved, value)) _ = ToggleShortcutSuffixAsync(value); }
        }

        public bool IsDetailedBsodEnabled
        {
            get => _isDetailedBsodEnabled;
            set { if (SetProperty(ref _isDetailedBsodEnabled, value)) _ = ToggleDetailedBsodAsync(value); }
        }

        public bool IsVerboseLogonEnabled
        {
            get => _isVerboseLogonEnabled;
            set { if (SetProperty(ref _isVerboseLogonEnabled, value)) _ = ToggleVerboseLogonAsync(value); }
        }

        public bool IsUtcHwClockEnabled
        {
            get => _isUtcHwClockEnabled;
            set { if (SetProperty(ref _isUtcHwClockEnabled, value)) _ = ToggleUtcHwClockAsync(value); }
        }

        public ICommand RestartExplorerCommand { get; }
        public ICommand ApplyProductivityPresetCommand { get; }
        public ICommand GoToSafeGuardCommand { get; }

        public CustomizationViewModel()
        {
            RestartExplorerCommand = new AsyncRelayCommand(RestartExplorerAsync, p => !_busy);
            ApplyProductivityPresetCommand = new AsyncRelayCommand(ApplyProductivityPresetAsync, p => !_busy && !IsLockedBySafeGuard);
            GoToSafeGuardCommand = new RelayCommand(p => S.RequestNavigate("backup"));

            S.PropertyChanged += (s, e) => OnPropertyChanged(nameof(IsLockedBySafeGuard));
            RefreshStatusAsync();
        }

        public async void RefreshStatusAsync()
        {
            try
            {
                var st = await S.Optimizer.Customization.GetStatusAsync();
                _isClassicContextMenuEnabled = st.IsClassicContextMenuEnabled;
                _isTaskbarEndTaskEnabled = st.IsTaskbarEndTaskEnabled;
                _isTakeOwnershipEnabled = st.IsTakeOwnershipEnabled;
                _isRecommendedSectionHidden = st.IsRecommendedSectionHidden;
                _isTaskbarLeftAligned = st.IsTaskbarLeftAligned;
                _isTaskbarButtonsUngrouped = st.IsTaskbarButtonsUngrouped;
                _isExplorerOpenThisPc = st.IsExplorerOpenThisPc;
                _isHomeAndGalleryHidden = st.IsHomeAndGalleryHidden;
                _isFileExtensionsVisible = st.IsFileExtensionsVisible;
                _isHiddenFilesVisible = st.IsHiddenFilesVisible;
                _isCompactViewEnabled = st.IsCompactViewEnabled;
                _isLongPathsEnabled = st.IsLongPathsEnabled;
                _isShortcutSuffixRemoved = st.IsShortcutSuffixRemoved;
                _isDetailedBsodEnabled = st.IsDetailedBsodEnabled;
                _isVerboseLogonEnabled = st.IsVerboseLogonEnabled;
                _isUtcHwClockEnabled = st.IsUtcHwClockEnabled;

                OnPropertyChanged(string.Empty);
            }
            catch { }
        }

        private async Task ToggleClassicContextMenuAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetClassicContextMenuEnabledAsync(enable);
                S.Notify("Menú contextual clásico de Windows 10 " + (enable ? "activado" : "desactivado"));
                await S.Optimizer.Customization.RestartExplorerAsync();
            }
            finally { _busy = false; }
        }

        private async Task ToggleTaskbarEndTaskAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetTaskbarEndTaskEnabledAsync(enable);
                S.Notify("Opción 'Finalizar tarea' en barra de tareas " + (enable ? "activada" : "desactivada"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleTakeOwnershipAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetTakeOwnershipEnabledAsync(enable);
                S.Notify("Opción 'Tomar posesión' (Take Ownership) " + (enable ? "añadida al menú contextual" : "removida"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleRecommendedSectionAsync(bool hide)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetRecommendedSectionHiddenAsync(hide);
                S.Notify("Sección 'Recomendados' del Menú Inicio " + (hide ? "ocultada" : "visible"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleTaskbarAlignmentAsync(bool left)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetTaskbarAlignmentLeftAsync(left);
                S.Notify("Barra de tareas alineada a: " + (left ? "la Izquierda" : "el Centro"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleTaskbarButtonsUngroupedAsync(bool ungroup)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetTaskbarButtonsUngroupedAsync(ungroup);
                S.Notify("Botones de la barra de tareas: " + (ungroup ? "Desagrupados con etiquetas" : "Agrupados"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleExplorerOpenThisPcAsync(bool thisPc)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetExplorerOpenThisPcAsync(thisPc);
                S.Notify("Explorador se abrirá en: " + (thisPc ? "Este equipo" : "Inicio"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleHomeAndGalleryAsync(bool hide)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetHomeAndGalleryHiddenAsync(hide);
                S.Notify("Inicio y Galería en panel lateral " + (hide ? "ocultados" : "mostrados"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleFileExtensionsAsync(bool visible)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetFileExtensionsVisibleAsync(visible);
                S.Notify("Extensiones de archivos " + (visible ? "visibles" : "ocultas"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleHiddenFilesAsync(bool visible)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetHiddenFilesVisibleAsync(visible);
                S.Notify("Archivos ocultos " + (visible ? "visibles" : "ocultos"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleCompactViewAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetCompactViewEnabledAsync(enable);
                S.Notify("Vista compacta de carpetas " + (enable ? "activada" : "desactivada"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleLongPathsAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetLongPathsEnabledAsync(enable);
                S.Notify("Rutas largas (>260 caracteres) " + (enable ? "habilitadas" : "deshabilitadas"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleShortcutSuffixAsync(bool remove)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetShortcutSuffixRemovedAsync(remove);
                S.Notify("Sufijo '- Acceso directo' " + (remove ? "removido" : "restaurado"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleDetailedBsodAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetDetailedBsodEnabledAsync(enable);
                S.Notify("Pantalla BSOD detallada " + (enable ? "activada" : "desactivada"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleVerboseLogonAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetVerboseLogonEnabledAsync(enable);
                S.Notify("Mensajes detallados de inicio de sesión " + (enable ? "activados" : "desactivados"));
            }
            finally { _busy = false; }
        }

        private async Task ToggleUtcHwClockAsync(bool enable)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await S.Optimizer.Customization.SetUtcHwClockEnabledAsync(enable);
                S.Notify("Reloj de hardware en UTC (Dual Boot) " + (enable ? "activado" : "desactivado"));
            }
            finally { _busy = false; }
        }

        private async Task RestartExplorerAsync(object param)
        {
            _busy = true;
            S.Notify("Reiniciando Explorador de Windows (explorer.exe)...");
            try
            {
                await S.Optimizer.Customization.RestartExplorerAsync();
                S.Notify("Explorador reiniciado con éxito.");
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task ApplyProductivityPresetAsync(object param)
        {
            var confirm = MessageBox.Show(
                "¿Deseas aplicar la personalización de Máxima Productividad para Windows 11?\n\n" +
                "• Menú contextual clásico de Windows 10\n" +
                "• Botón 'Finalizar tarea' en barra de tareas\n" +
                "• Ocultar sección 'Recomendados' del menú Inicio\n" +
                "• Abrir Explorador en 'Este equipo'\n" +
                "• Ocultar Galería e Inicio del panel lateral\n" +
                "• Mostrar siempre extensiones de archivo y archivos ocultos\n" +
                "• Vista compacta de carpetas\n" +
                "• Habilitar rutas largas (>260 caracteres)\n" +
                "• Pantalla BSOD detallada",
                "Aplicar Configuración de Productividad", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            _busy = true;
            S.Notify("Aplicando personalización de productividad...");

            try
            {
                await S.Optimizer.Customization.SetClassicContextMenuEnabledAsync(true);
                await S.Optimizer.Customization.SetTaskbarEndTaskEnabledAsync(true);
                await S.Optimizer.Customization.SetTakeOwnershipEnabledAsync(true);
                await S.Optimizer.Customization.SetRecommendedSectionHiddenAsync(true);
                await S.Optimizer.Customization.SetExplorerOpenThisPcAsync(true);
                await S.Optimizer.Customization.SetHomeAndGalleryHiddenAsync(true);
                await S.Optimizer.Customization.SetFileExtensionsVisibleAsync(true);
                await S.Optimizer.Customization.SetHiddenFilesVisibleAsync(true);
                await S.Optimizer.Customization.SetCompactViewEnabledAsync(true);
                await S.Optimizer.Customization.SetLongPathsEnabledAsync(true);
                await S.Optimizer.Customization.SetDetailedBsodEnabledAsync(true);
                await S.Optimizer.Customization.RestartExplorerAsync();

                RefreshStatusAsync();
                S.Notify("¡Personalización de productividad aplicada con éxito!");
                S.Log("Productividad Aplicada", "Menú clásico, Este equipo y explorador configurados", "Interfaz", "Exitoso", "\uE771", "Accent");
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }
    }
}
