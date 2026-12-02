# CAMBIOS-REALIZADOS (sobre OPTIRIUM_FASE2_2acc2e)
No compilado ni probado. Vuelve a publicar `publish_final` y recompila el instalador.
1. `OPTIRIUM_Installer.iss`: BOM UTF-8 restaurado.
2. `SmartSvcHostService`: `ReadWindowedOptBaseline()` guarda el estado del indicador `SwapEffectUpgradeEnable` (1/0/-1).
3. `OptimizerService.RevertAllAsync`: revierte la cadena de juegos en ventana tocando solo ese indicador (conserva VRR/Auto HDR); mantiene el camino DWORD heredado.
4. `OptimizerService.RevertAllAsync`: SysMain `Start=3` -> `demand`; con -1 y servicio desactivado vuelve a automatico.
