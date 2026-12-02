using System;
using System.Windows;
using Microsoft.Win32;

namespace OPTIRIUM_FASE2.Services
{
    public static class ThemeManager
    {
        public static bool IsDark { get; private set; }

        /// <summary>Cambia el tema en caliente reemplazando el diccionario de colores (índice 0) y sincronizando WPF-UI.</summary>
        public static void Apply(bool dark)
        {
            IsDark = dark;
            var uri = new Uri("pack://application:,,,/OPTIRIUM;component/Themes/" + (dark ? "DarkTheme" : "LightTheme") + ".xaml", UriKind.Absolute);
            var dict = new ResourceDictionary { Source = uri };
            var merged = Application.Current.Resources.MergedDictionaries;
            if (merged.Count > 0) merged[0] = dict; else merged.Insert(0, dict);

            // Sincronizar el motor de temas de WPF-UI (Fluent Design)
            try
            {
                Wpf.Ui.Appearance.ApplicationThemeManager.Apply(
                    dark ? Wpf.Ui.Appearance.ApplicationTheme.Dark : Wpf.Ui.Appearance.ApplicationTheme.Light);
            }
            catch { }
        }

        public static bool SystemPrefersDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return !(v is int && (int)v == 1);
                }
            }
            catch { return true; }
        }

        /// <summary>Aplica el tema según las preferencias guardadas.</summary>
        public static void ApplyFromSettings()
        {
            Apply(SettingsStore.FollowSystem ? SystemPrefersDark() : SettingsStore.Dark);
        }

        public static void StartWatchingSystem()
        {
            SystemEvents.UserPreferenceChanged += (s, e) =>
            {
                if (!SettingsStore.FollowSystem) return;
                Application.Current.Dispatcher.BeginInvoke(new Action(ApplyFromSettings));
            };
        }
    }
}
