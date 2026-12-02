# INFORME - verificacion de OPTIRIUM_FASE2_2acc2e
Alcance: revision estatica y comparacion de binarios; no compile ni ejecute. El instalador compilado no se pudo abrir.

## Confirmado
- `publish_final/OPTIRIUM.exe` (04/11 08:26) es posterior a los fuentes (08:24:58). `OPTIRIUM_Setup_v2.0.exe` (49.8 MB, 08:27:32) existe.
- Task.Run en `--revert-silent`, reversion sin forzar con -1 (Game Mode/hibernacion), `OriginalHvci` y `OriginalSysMain` separados, `ShellExec('runas')` de respaldo y `UninstallSilent()`.
- `DirectXUserGlobalSettings` ahora se lee y escribe como cadena, conservando las demas opciones.

## Problemas
| # | Sev. | Problema | Estado |
|---|---|---|---|
| 1 | Media | **El `.iss` entregado NO tiene BOM UTF-8**, al contrario de lo que dice el resumen. Se perdio al editar. El instalador compilado a las 08:27 muestra el mensaje con caracteres rotos. | Corregido: recompilar el instalador |
| 2 | Alta | Al escribir ahora una CADENA, la reversion (que solo trataba DWORD) **ya no revierte** el ajuste de juegos en ventana. Ademas la linea base lo leia como DWORD y siempre guardaba -1. | Corregido: la linea base lee el indicador y la reversion restaura solo `SwapEffectUpgradeEnable` |
| 3 | Baja | SysMain `Start=3` (manual) se restauraba como automatico. | Corregido (`demand`) |
| 4 | Baja | Con `OriginalSysMain == -1` (equipos con `settings.ini` previo) SysMain quedaba desactivado. | Corregido: si esta desactivado ahora, vuelve al automatico |
| 5 | Media | `-1` significa a la vez "no existia" y "no capturado" (equipos con `settings.ini` previo). En HAGS/VBS/HVCI/MPO se borra la clave en ambos casos. Solucion de fondo: usar -2 = "sin captura" y no tocar. | Pendiente |
| 6 | Baja | Con la linea base de un equipo previo, el indicador de juegos en ventana se quita aunque el usuario lo tuviera en 1. | Limitacion |
| 7 | Baja | `0 errores, 0 advertencias` y los tiempos del documento no los pude verificar. | - |
