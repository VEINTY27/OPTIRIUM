# INFORME TÉCNICO Y PLAN ESTRATÉGICO DE OPTIMIZACIÓN — MODO LABORATORIO
**Proyecto:** OPTIRIUM (Optimización Segura de Windows)  
**Fecha de emisión:** Noviembre 2026  
**Entorno de referencia:** Laboratorios de Programación y Virtualización en Hardware Convencional  

---

## 1. Resumen Ejecutivo y Contexto Real del Hardware

Este documento consolida la auditoría técnica, la resolución de cuellos de botella empíricos y el plan de optimización de Windows para equipos de laboratorio educativo.

### Ficha Técnica de la Máquina de Pruebas Auditada
A partir de los registros de telemetría de OPTIRIUM (`resumen.json`, `claves_registro.csv`, `optirium_trace.log`):
* **Equipo:** Lenovo ThinkCentre (Modelo 10BBA0SV00).
* **Procesador:** Intel Core i3-4150 @ 3.50 GHz (Haswell 4ta Gen, 2 núcleos / 4 hilos lógicos).
* **Gráficos:** Intel HD Graphics 4400 (WDDM 1.3 / DirectX 11.1).
* **Memoria RAM:** **4,010 MB (~4 GB DDR3)**.
* **Almacenamiento:** **HDD Seagate Barracuda 500GB 7200 RPM (ST500DM002-1BD142)**, SATA III.
* **Sistema Operativo:** Windows 11 Home 25H2 (Build 26200.8037).
* **Carga de software:** Visual Studio Code, Oracle VirtualBox 7.2.22, Eclipse Temurin JDK 21, Liberica JDK 23, Python 3.13, Arduino IDE, MS Office 2016, Brave y Edge.

> **Conclusión del entorno:** Es el escenario clásico de una institución educativa: un sistema operativo moderno (Windows 11) corriendo sobre hardware heredado (Core i3, 4 GB RAM y disco mecánico HDD). Cualquier optimización debe mitigar la física del hardware, no aplicar recetas genéricas.

---

## 2. Diagnóstico de Pruebas Anteriores: ¿Por qué dio "0 mejoraron, 6 empeoraron"?

La auditoría de las métricas de prueba (`Informe.md` del 17 y 18 de noviembre) reveló con exactitud matemática las causas del resultado:

| Hallazgo en la Prueba | Causa Técnica Real | Impacto |
| :--- | :--- | :--- |
| **RAM en uso subió a 86.5% (540 MB libres)** | `msedge.exe` (11 instancias) + `msedgewebview2.exe` estaban abiertos consumiendo **1,305.3 MB de RAM**. | **El 32% de toda la RAM física de la máquina** estaba secuestrada por el navegador durante el test. |
| **Disco al 623.8% (Cola promedio de 4.8)** | **No hubo reinicio entre la fase "Antes" y "Después".** Se midió la resaca de I/O de PowerShell, OPTIRIUM y VSS (Instantáneas de volumen) escribiendo en el HDD. | Falso empeoramiento por medición en caliente sin tiempo de enfriamiento. |
| **Tiempo de arranque: 158.5 segundos** | **SysMain (`Start=4`) y Prefetch (`EnablePrefetcher=0`) estaban deshabilitados.** | En un HDD, apagar Prefetch destruye el orden de lectura en el plato magnético, disparando los tiempos de arranque. |
| **Fallo en remoción de AppX (Xbox, Teams)** | Timeouts rígidos de 60 segundos en `Remove-AppxPackage`. | Con la cola de disco saturada, PowerShell tardó más de 1 minuto y abortó la desinstalación. |
| **HAGS forzado en registro (`HwSchMode=2`)** | La gráfica Intel HD 4400 es WDDM 1.3 (HAGS requiere WDDM 2.7+). | Sobrecarga inútil de registros que puede generar micro-conflictos en el DWM. |

---

## 3. Realidad de Ingeniería: ¿Qué ocurre con el "Kernel de Windows"?

* **Windows NT no es Linux:** El kernel de Windows (`ntoskrnl.exe`) es cerrado, monolítico-híbrido y está blindado por **Kernel Patch Protection (KPP / PatchGuard)**.
* **No se pueden "borrar módulos del kernel":** Cualquier intento de recortar, alterar o parchear binarios o estructuras del kernel produce un **BSOD (Pantalla Azul)** inmediato.
* **Donde sí se optimiza:** La verdadera optimización profunda se realiza a través de directivas del subsistema de E/S (I/O), políticas del planificador multimedia (MMCSS), conmutación de hipervisores en el BCD y mitigación de cuellos de botella de memoria y disco.

---

## 4. Plan Maestro de Optimización para Laboratorio (Las 5 Reglas)

### Regla 1: Modo HDD Inteligente (Salvavidas del Disco Mecánico)
* **Mantener SysMain y Prefetch ACTIVOS:**
  * `SysMain`: Servicio en Automático (`sc config SysMain start= auto`).
  * `Prefetch`: Habilitado para arranque y aplicaciones (`EnablePrefetcher = 3` en `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters`).
* **Desactivar Registro de Último Acceso en NTFS:**
  * Evita miles de escrituras en disco cada vez que un compilador lee librerías.
  * Comando: `fsutil behavior set disablelastaccess 1`
* **Compresión de Binarios del Sistema (CompactOS):**
  * Reduce entre 4 y 8 GB de archivos de Windows y acelera la lectura en HDDs.
  * Comando: `compact.exe /CompactOS:always`
* **Timeouts de AppX adaptativos:**
  * Subir el timeout de desinstalación de paquetes de 60 a 180 segundos cuando se detecte un HDD.

---

### Regla 2: Contención Estricta de Memoria RAM (Para 4–8 GB)
* **Cerrar Microsoft Edge en Segundo Plano (Recupera ~1 GB de RAM):**
  * Evitar que Edge precargue procesos invisibles al iniciar sesión o al pulsar la X:
    * `HKLM\SOFTWARE\Policies\Microsoft\Edge\StartupBoostEnabled` = `0` (DWORD)
    * `HKLM\SOFTWARE\Policies\Microsoft\Edge\BackgroundModeEnabled` = `0` (DWORD)
* **Garantizar Compresión de Memoria Activa:**
  * NUNCA desactivarla. Comprimir páginas en RAM evita volcarlas al lentísimo `pagefile.sys` del disco mecánico.
  * Comando: `Enable-MMAgent -mc`
* **Fijar el Archivo de Paginación (`pagefile.sys`):**
  * Establecer un tamaño fijo (ej. Inicial: 8192 MB, Máximo: 8192 MB). Evita que Windows fragmente dinámicamente el archivo por todo el plato del disco.
* **Agrupación de Servicios `svchost`:**
  * Configurar `SvcHostSplitThresholdInKB` acorde a 4 GB para reducir el número de procesos residentes.

---

### Regla 3: Desbloqueo de Virtualización y Compilación Rápida
* **Conmutador de Hipervisor (Hyper-V vs VirtualBox / VMware):**
  * Si se usa VirtualBox o VMware en PCs con 4 GB de RAM, Hyper-V no debe interceptar el procesador:
    * **Modo VirtualBox / VMware nativo:** `bcdedit /set hypervisorlaunchtype off` (requiere reinicio).
    * **Modo Hyper-V / WSL2:** `bcdedit /set hypervisorlaunchtype auto`.
* **Desactivar HVCI / Integridad de Memoria (Aislamiento del Núcleo):**
  * Libera entre un 10% y 25% de rendimiento sostenido de CPU y virtualización en procesadores antiguos.
  * Registro: `HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity\Enabled` = `0`
* **Exclusiones Estratégicas de Microsoft Defender:**
  * Sin desactivar el antivirus global, excluir los procesos de desarrollo y extensiones de discos virtuales:
    ```powershell
    Add-MpPreference -ExclusionProcess "javac.exe", "java.exe", "python.exe", "MSBuild.exe", "code.exe", "VirtualBoxVM.exe"
    Add-MpPreference -ExclusionExtension ".vdi", ".vmdk", ".obj", ".pdb"
    ```

---

### Regla 4: Prioridad de CPU, Red y Ajustes "Ocultos"
* **Plan de Energía "Máximo Rendimiento" (*Ultimate Performance*):**
  * Elimina micro-retrasos de cambio de frecuencia y *Core Parking* durante compilaciones.
  * Desbloqueo: `powercfg -duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61`
* **Prioridad Total de CPU al Primer Plano (`SystemResponsiveness`):**
  * Por defecto Windows reserva 20% de CPU para tareas secundarias. Forzar al 100%:
    * `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\SystemResponsiveness` = `0`
    * `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\NetworkThrottlingIndex` = `ffffffff` (hex)
* **Desactivar Retardo de 200 ms en Desarrollo Local (Algoritmo de Nagle):**
  * Para servidores locales de desarrollo (Node, Apache, Python, Java sockets):
    * En `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{GUID}`:
      * `TcpAckFrequency` = `1` (DWORD)
      * `TCPNoDelay` = `1` (DWORD)
* **No forzar HAGS en Gráficas Antiguas:**
  * En GPUs Intel HD 4000/4400/4600 mantener `HwSchMode` en `0` (desactivado).

---

### Regla 5: Mantenimiento Silencioso y Cierre de Jornada
* **Apagado y Reinicio Rápido:**
  * Reducir el tiempo de espera de servicios colgados al apagar:
    * `HKLM\SYSTEM\CurrentControlSet\Control\WaitToKillServiceTimeout` = `"2000"` (2 segundos).
* **Silenciar Telemetría Pesada que Satuta el HDD:**
  * Desactivar tareas programadas que disparan el disco al 100% durante clases:
    ```powershell
    Disable-ScheduledTask -TaskName "\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser"
    Disable-ScheduledTask -TaskName "\Microsoft\Windows\Customer Experience Improvement Program\Consolidator"
    ```
* **No reinventar congeladores de disco en C#:**
  * Para la restauración final de día en laboratorios, utilizar software especializado de filtrado de disco a nivel de sector (Deep Freeze, Toolwiz Time Freeze o perfiles obligatorios `.man`), evitando soluciones frágiles basadas en limpiar carpetas temporales.

---

## 5. Metodología Obligatoria para Pruebas Científicas Válidas

Para comprobar que OPTIRIUM realmente mejora el sistema en las próximas pruebas:

1. **Línea Base ("ANTES"):**
   * Cerrar navegadores (Edge/Brave), IDEs y máquinas virtuales.
   * Esperar 2 minutos en reposo.
   * Ejecutar la captura de datos "ANTES".
2. **Aplicación:**
   * Aplicar el perfil de optimización con OPTIRIUM.
3. **Reinicio Obligatorio:**
   * **Reiniciar el equipo.** (Los ajustes de `svchost`, plan de energía, directivas de Edge y servicios del kernel solo cobran vida tras el reinicio).
4. **Medición ("DESPUÉS"):**
   * Tras iniciar sesión, esperar 3 minutos de estabilización en reposo.
   * Ejecutar la captura de datos "DESPUÉS".

Siguiendo este protocolo y aplicando estas reglas, la RAM disponible en reposo pasará de los **540 MB críticos a ~1,500 MB libres**, el tiempo de arranque descenderá notablemente y el disco HDD operará de forma fluida.
