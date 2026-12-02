using System.Collections.Generic;
using System.Linq;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private NavItem _selected;
        public AppSession S { get { return AppSession.Instance; } }
        public List<NavItem> NavItems { get; private set; }

        public MainViewModel()
        {
            NavItems = new List<NavItem>
            {
                new NavItem { Key = "dashboard",     Title = "Panel Principal",       Icon = "\uE9D9", ViewModel = new DashboardViewModel() },
                new NavItem { Key = "backup",        Title = "Copia de Seguridad",   Icon = "\uEA18", ViewModel = new BackupViewModel() },
                new NavItem { Key = "ai",            Title = "Privacidad e IA",       Icon = "\uE708", ViewModel = new AiPauseViewModel() },
                new NavItem { Key = "gaming",        Title = "Rendimiento y Gaming", Icon = "\uE7FC", ViewModel = new GamingPerformanceViewModel() },
                new NavItem { Key = "customization", Title = "Personalización Win 11",Icon = "\uE771", ViewModel = new CustomizationViewModel() },
                new NavItem { Key = "clean",         Title = "Limpieza del Sistema", Icon = "\uE74D", ViewModel = new CleanerViewModel() },
                new NavItem { Key = "memory",        Title = "Optimización de Memoria", Icon = "\uE945", ViewModel = new MemoryViewModel() },
                new NavItem { Key = "settings",      Title = "Configuración y Registro", Icon = "\uE713", ViewModel = new SettingsViewModel() }
            };
            _selected = NavItems[0];
            S.NavigateRequested += Navigate;
        }

        public NavItem SelectedNav
        {
            get { return _selected; }
            set { if (value != null && SetProperty(ref _selected, value)) OnPropertyChanged("CurrentPage"); }
        }
        public ViewModelBase CurrentPage { get { return _selected.ViewModel; } }

        public void Navigate(string key)
        {
            var item = NavItems.FirstOrDefault(n => n.Key == key);
            if (item != null) SelectedNav = item;
        }
    }
}
