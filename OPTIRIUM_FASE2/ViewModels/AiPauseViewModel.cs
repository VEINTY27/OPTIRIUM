using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using OPTIRIUM_FASE2.Helpers;
using OPTIRIUM_FASE2.Models;
using OPTIRIUM_FASE2.Services;

namespace OPTIRIUM_FASE2.ViewModels
{
    public class AiPauseViewModel : ViewModelBase
    {
        private bool _busy;
        public AppSession S { get { return AppSession.Instance; } }
        public List<PauseItem> Items { get; private set; }
        public ICommand ApplyCommand { get; private set; }
        public ICommand RestoreDefaultsCommand { get; private set; }
        public ICommand GoToSafeGuardCommand { get; private set; }

        public bool IsLockedBySafeGuard => !S.IsProtected;

        public AiPauseViewModel()
        {
            Items = new List<PauseItem>
            {
                new PauseItem
                {
                    Id = "copilot",
                    Title = "Inhabilitar Microsoft Copilot",
                    Icon = "\uE99A",
                    Tone = "Violet",
                    Mb = 320,
                    Description = "Desactiva Copilot en el Registro y oculta su icono en la barra de tareas.",
                    Benefit = "Evita procesos de IA residentes en segundo plano",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "recall",
                    Title = "Inhabilitar Windows Recall e Indexación por IA",
                    Icon = "\uE722",
                    Tone = "Accent",
                    Mb = 140,
                    Description = "Desactiva el análisis automático y captura periódica de pantalla de Windows Recall.",
                    Benefit = "Reduce ciclos continuos de CPU y disco",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "widgets",
                    Title = "Inhabilitar Widgets y Noticias de MSN",
                    Icon = "\uE8A1",
                    Tone = "Accent",
                    Mb = 120,
                    Description = "Desactiva los feeds de noticias y widgets web en la barra de tareas de Windows 11.",
                    Benefit = "Ahorra memoria y detiene conexiones de red continuas",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "telemetry",
                    Title = "Deshabilitar Telemetría y Experiencias de Diagnóstico",
                    Icon = "\uE968",
                    Tone = "Neutral",
                    Mb = 75,
                    Description = "Detiene los servicios DiagTrack, dmwappushservice y las tareas de recolección de Windows.",
                    Benefit = "Disminuye escrituras a disco y tráfico de datos en red",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "deliveryopt",
                    Title = "Optimizar Entrega de Actualizaciones P2P (Delivery Optimization)",
                    Icon = "\uE896",
                    Tone = "Accent",
                    Mb = 55,
                    Description = "Configura Delivery Optimization en modo 'Solo HTTP', evitando que tu equipo suba parches a otros PCs.",
                    Benefit = "Ahorra ancho de banda y uso de CPU en red",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "bgservices",
                    Title = "Pausar Servicios en Segundo Plano Prescindibles",
                    Icon = "\uE945",
                    Tone = "Neutral",
                    Mb = 65,
                    Description = "Pasa a inicio manual servicios secundarios (Mapas offline, Fax, Registro Remoto y diagsvc).",
                    Benefit = "Reduce el número de procesos cargados al iniciar",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "bingsearch",
                    Title = "Desactivar Búsqueda Web de Bing en Menú Inicio",
                    Icon = "\uE721",
                    Tone = "Accent",
                    Mb = 45,
                    Description = "Evita que Windows envíe pulsaciones de teclado a Bing al buscar aplicaciones locales.",
                    Benefit = "Búsquedas locales instantáneas y privadas sin consumo de red",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "targetads",
                    Title = "Inhabilitar Anuncios Dirigidos e Historial en la Nube",
                    Icon = "\uE8D4",
                    Tone = "Neutral",
                    Mb = 35,
                    Description = "Desactiva el ID publicitario de Windows, el historial Timeline en la nube y avisos de feedback.",
                    Benefit = "Detiene la recolección periódica de hábitos de uso",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "edge",
                    Title = "Optimización y Privacidad en Microsoft Edge",
                    Icon = "\uE774",
                    Tone = "Accent",
                    Mb = 80,
                    Description = "Desactiva Startup Boost, procesos en segundo plano, barra lateral y telemetría de compras en Edge.",
                    Benefit = "Evita que Edge consuma RAM en segundo plano sin estar abierto",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "notepadai",
                    Title = "Desactivar Funciones de IA en Bloc de Notas",
                    Icon = "\uE70F",
                    Tone = "Neutral",
                    Mb = 25,
                    Description = "Desactiva la generación de texto por IA y telemetría en el Bloc de Notas de Windows 11.",
                    Benefit = "Editor ligero tradicional sin consumo de recursos en la nube",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "xbox",
                    Title = "Optimizar Servicios y Superposiciones de Xbox",
                    Icon = "\uE7FC",
                    Tone = "Accent",
                    Mb = 50,
                    Description = "Pasa a inicio manual servicios secundarios de Xbox (XblAuthManager, XboxNetApi) y desactiva superposiciones GameBar.",
                    Benefit = "Libera procesos en segundo plano al iniciar sin afectar tus juegos",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "paintai",
                    Title = "Inhabilitar IA en Microsoft Paint",
                    Icon = "\uE790",
                    Tone = "Neutral",
                    Mb = 35,
                    Description = "Desactiva Cocreator, Image Creator, Generative Fill y borrado inteligente con IA.",
                    Benefit = "Evita conexiones de red y procesamiento innecesario de imágenes",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "officeai",
                    Title = "Bloquear Telemetría e IA en Office 365",
                    Icon = "\uE8D4",
                    Tone = "Neutral",
                    Mb = 45,
                    Description = "Desactiva el entrenamiento de IA con tus documentos y bloquea telemetría de Office.",
                    Benefit = "Privacidad absoluta para tus documentos personales y laborales",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "clicktodo",
                    Title = "Desactivar Click to Do y Agentes de IA",
                    Icon = "\uE99A",
                    Tone = "Violet",
                    Mb = 85,
                    Description = "Desactiva conectores de agentes de IA, Click to Do y el servicio de fondo Windows AI Fabric.",
                    Benefit = "Ahorra memoria y ciclos de CPU continuos en Windows 11",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "thirdpartytelem",
                    Title = "Bloquear Telemetría de Terceros",
                    Icon = "\uE968",
                    Tone = "Accent",
                    Mb = 60,
                    Description = "Detiene la recolección de datos oculta de NVIDIA, Adobe, VS Code, PowerShell y CCleaner.",
                    Benefit = "Corta el rastreo externo de controladores y software instalado",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "bitlocker",
                    Title = "Prevenir Encriptación Forzada BitLocker",
                    Icon = "\uE72E",
                    Tone = "Neutral",
                    Mb = 10,
                    Description = "Evita que Windows 11 encripte unidades automáticamente sin consentimiento ni respaldar claves.",
                    Benefit = "Previene bloqueos de arranque o pérdida accidental de datos",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "wpbt",
                    Title = "Desactivar Inyección UEFI (WPBT)",
                    Icon = "\uEA18",
                    Tone = "Accent",
                    Mb = 15,
                    Description = "Bloquea la tabla binaria de Windows para que la BIOS/UEFI no instale software no deseado.",
                    Benefit = "Garantiza un sistema limpio de bloatware del fabricante",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "wifisense",
                    Title = "Inhabilitar WiFi-Sense",
                    Icon = "\uE701",
                    Tone = "Neutral",
                    Mb = 10,
                    Description = "Desactiva compartir contraseñas de red con contactos y conectarse a hotspots sugeridos.",
                    Benefit = "Mayor seguridad y privacidad para tus conexiones inalámbricas",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "apppermissions",
                    Title = "Restringir Permisos Globales de Apps",
                    Icon = "\uE72D",
                    Tone = "Accent",
                    Mb = 20,
                    Description = "Bloquea el acceso indiscriminado de apps a la cámara, micrófono, ubicación, contactos y diagnósticos.",
                    Benefit = "Control estricto de privacidad del hardware del equipo",
                    IsPaused = true
                },
                new PauseItem
                {
                    Id = "ucpd",
                    Title = "Desbloquear Asociación de Navegadores (UCPD)",
                    Icon = "\uE774",
                    Tone = "Accent",
                    Mb = 15,
                    Description = "Desactiva el controlador UCPD y su tarea programada que bloquean la libre elección de navegador web predeterminado.",
                    Benefit = "Libertad total para configurar Chrome, Brave, Firefox, etc., sin bloqueos de Edge",
                    IsPaused = false
                },
                new PauseItem
                {
                    Id = "securityupdates",
                    Title = "Directiva de Actualizaciones Seguras (Windows Update)",
                    Icon = "\uEA18",
                    Tone = "Neutral",
                    Mb = 20,
                    Description = "Pospone actualizaciones mayores de características 365 días; mantiene parches de seguridad mensuales y previene reinicios no programados.",
                    Benefit = "Protección contra fallos de nuevas versiones de Windows sin perder parches críticos",
                    IsPaused = false
                }
            };

            foreach (var it in Items)
            {
                it.PropertyChanged += (s, e) => OnPropertyChanged(string.Empty);
            }
            S.PropertyChanged += (s, e) => OnPropertyChanged(string.Empty);

            ApplyCommand = new AsyncRelayCommand(ApplyAsync, p => !_busy);
            RestoreDefaultsCommand = new AsyncRelayCommand(RestoreAsync, p => !_busy);
            GoToSafeGuardCommand = new RelayCommand(p => S.RequestNavigate("backup"));

            // Sincronizar el estado real de Windows
            CheckSystemStatusAsync();
        }

        private async void CheckSystemStatusAsync()
        {
            try
            {
                var st = await S.Optimizer.IAPurge.GetCurrentStatusAsync();
                if (!_busy)
                {
                    void SetStatus(string id, bool val)
                    {
                        var it = Items.FirstOrDefault(x => x.Id == id);
                        if (it != null) it.IsPaused = val;
                    }

                    SetStatus("copilot", st.CopilotDisabled);
                    SetStatus("recall", st.RecallDisabled);
                    SetStatus("widgets", st.WidgetsDisabled);
                    SetStatus("telemetry", st.TelemetryDisabled);
                    SetStatus("edge", st.EdgeBackgroundDisabled);
                    SetStatus("targetads", st.WindowsSuggestionsDisabled);
                    SetStatus("paintai", st.PaintAiDisabled);
                    SetStatus("officeai", st.OfficeAiDisabled);
                    SetStatus("clicktodo", st.ClickToDoDisabled);
                    SetStatus("thirdpartytelem", st.ThirdPartyTelemetryDisabled);
                    SetStatus("bitlocker", st.BitLockerAutoEncryptionPrevented);
                    SetStatus("wpbt", st.WpbtDisabled);
                    SetStatus("wifisense", st.WiFiSenseDisabled);
                    SetStatus("apppermissions", st.AppPermissionsRestricted);
                    SetStatus("ucpd", st.UcpdDisabled);
                    SetStatus("securityupdates", st.SecurityUpdatesOnlyEnabled);

                    OnPropertyChanged(string.Empty);
                }
            }
            catch { }
        }

        public int RecoverMb { get { return Items.Where(i => i.IsPaused).Sum(i => i.Mb); } }
        public double RecoverPercent { get { return Math.Min(100, RecoverMb / 900.0 * 100); } }
        public string RecoverText { get { return "+" + RecoverMb; } }
        public string RecoverEquivalent
        {
            get
            {
                return RecoverMb == 0
                    ? "Seleccione directivas para estimar la memoria liberada."
                    : "Estimación teórica de recursos liberados al inhabilitar servicios en segundo plano.";
            }
        }

        public double BeforePercent { get { return S.UsedPercent; } }
        public string BeforeText { get { return string.Format("Uso de memoria antes de purga ({0})", S.UsedText); } }
        public string BeforeLevel { get { return S.UsedPercent + "% ocupada"; } }
        public double AfterPercent
        {
            get
            {
                return Math.Round(Math.Max(0, S.TotalMb * S.UsedPercent / 100.0 - RecoverMb) / S.TotalMb * 100);
            }
        }
        public string AfterText
        {
            get
            {
                return string.Format("Proyección con servicios inactivos (~{0:0.0} / {1:0.0} GB)",
                    (S.TotalMb * AfterPercent / 100.0) / 1024.0, S.TotalGb);
            }
        }
        public string AfterLevel
        {
            get
            {
                return AfterPercent + "% (" + (AfterPercent < 70 ? "Carga moderada" : AfterPercent < 85 ? "Carga estándar" : "Carga elevada") + ")";
            }
        }
        public string RestoreHint
        {
            get
            {
                return S.BackupDone
                    ? "Respaldo listo: puedes revertir estos cambios cuando quieras."
                    : "Se recomienda crear primero un punto de restauración en Copia de Seguridad.";
            }
        }

        private async Task ApplyAsync(object p)
        {
            if (!S.IsAdministrator)
            {
                var ask = MessageBox.Show(
                    "Modificar directivas del sistema y deshabilitar servicios de telemetría requiere permisos de Administrador (UAC).\n\n¿Deseas reiniciar la aplicación como Administrador?",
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
                    "Crea un punto de restauración en «Copia de Seguridad» antes de modificar el sistema.\n\n" +
                    "Así podrás volver al estado anterior si algo no te convence.",
                    "Falta el respaldo", MessageBoxButton.OK, MessageBoxImage.Warning);
                S.Notify("Primero crea un punto de restauración en Copia de Seguridad.");
                S.RequestNavigate("backup");
                return;
            }

            _busy = true;
            S.Notify("Aplicando directivas en el Registro y deteniendo servicios...");

            try
            {
                bool anyPaused = Items.Any(i => i.IsPaused);
                bool ok = await S.Optimizer.ApplyPausesAsync(Items, null);

                if (ok)
                {
                    S.AiDone = anyPaused;
                    S.AiAppliedMb = anyPaused ? RecoverMb : 0;
                    S.Notify(anyPaused
                        ? "Directivas aplicadas correctamente. Servicios de fondo optimizados."
                        : "Directivas actualizadas. Todos los servicios permanecen habilitados.");
                }
                else
                {
                    MessageBox.Show(
                        "No se pudieron aplicar las directivas de Registro en el sistema.\n\n" +
                        "Verifique que la aplicación se ejecute con permisos de Administrador (clic derecho > 'Ejecutar como administrador').",
                        "Aviso de Privacidad", MessageBoxButton.OK, MessageBoxImage.Warning);
                    S.AiDone = false;
                    S.AiAppliedMb = 0;
                }

                S.Log("Purga de IA y Telemetría aplicada",
                    string.Format("Copilot: {0}, Recall: {1}, Widgets: {2}, DiagTrack: {3}",
                        Items[0].IsPaused ? "OFF" : "ON",
                        Items[1].IsPaused ? "OFF" : "ON",
                        Items[2].IsPaused ? "OFF" : "ON",
                        Items[3].IsPaused ? "OFF" : "ON"),
                    "Políticas de Registro", "~" + RecoverMb + " MB estimados", "\uE708", "Violet");

                S.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al aplicar las políticas:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }

        private async Task RestoreAsync(object p)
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
            S.Notify("Restaurando directivas originales de Windows...");

            try
            {
                bool ok = await S.Optimizer.IAPurge.RestoreAllDefaultsAsync();

                if (ok)
                {
                    foreach (var it in Items) it.IsPaused = false;
                    S.AiDone = false;
                    S.AiAppliedMb = 0;

                    S.Log("Servicios de IA y Telemetría restaurados", "Políticas restablecidas a valores de fábrica de Windows.", null, "Restaurado", "\uE7A7", "Accent");
                    S.Refresh();
                    S.Notify("Valores de fábrica de Windows restablecidos.");
                }
                else
                {
                    MessageBox.Show("No se pudieron restaurar todas las directivas.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al restaurar valores:\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _busy = false;
                OnPropertyChanged(string.Empty);
            }
        }
    }
}
