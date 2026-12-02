using System;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.ViewModels;

namespace OPTIRIUM_FASE2
{
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        public MainWindow()
        {
            InitializeComponent();

            try
            {
                var iconUri = new Uri("pack://application:,,,/OPTIRIUM;component/app_icon.ico", UriKind.RelativeOrAbsolute);
                Icon = System.Windows.Media.Imaging.BitmapFrame.Create(iconUri);
            }
            catch { }

            DataContext = new MainViewModel();
            StateChanged += (s, e) => UpdateMaximizeState();

            Loaded += (s, e) =>
            {
                // Limitar tamaño al área de trabajo visible de Windows (pantalla menos barra de tareas)
                var wa = SystemParameters.WorkArea;

                // Si la pantalla tiene baja resolución o alto escalado DPI, adaptar MinWidth/MinHeight
                if (wa.Height < MinHeight) MinHeight = Math.Max(400, wa.Height - 20);
                if (wa.Width < MinWidth) MinWidth = Math.Max(700, wa.Width - 20);

                if (Height > wa.Height - 30)
                {
                    Height = Math.Max(MinHeight, wa.Height - 40);
                }
                if (Width > wa.Width - 30)
                {
                    Width = Math.Max(MinWidth, wa.Width - 40);
                }

                double targetLeft = wa.Left + (wa.Width - Width) / 2.0;
                double targetTop = wa.Top + (wa.Height - Height) / 2.0;

                // Asegurar que la barra de título y el marco nunca queden fuera del área visible
                Left = Math.Max(wa.Left, targetLeft);
                Top = Math.Max(wa.Top, targetTop);
            };
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                Maximize_Click(sender, e);
            }
            else if (e.LeftButton == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) { WindowState = WindowState.Minimized; }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e) { Close(); }

        private void UpdateMaximizeState()
        {
            bool max = WindowState == WindowState.Maximized;
            // Al maximizar, Windows desborda la ventana unos píxeles: se compensa con margen.
            RootGrid.Margin = max ? new Thickness(7) : new Thickness(0);
            MaxGlyph.Text = (string)FindResource(max ? "IcoRestore" : "IcoMax");
        }
    }
}
