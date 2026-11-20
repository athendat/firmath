# 10: La app se cierra al cambiar de tema con la barra lateral

Spec: `.scratch/rediseno-winui/spec.md` (historias 16–33 y 34–49). Tickets 04 y 05. ADR 0004.

**What to fix:** Con la barra lateral del ticket 05 (la `NavigationView` de `MainWindow`), cambiar de tema en Ajustes varias veces seguidas cierra FIRMATH sin aviso, entre 2 y 10 s después de un cambio. En `main` antes del ticket 05, sin `NavigationView`, la misma secuencia no se cierra.

**Blocked by:** None.

**Status:** needs-triage

## Cómo se reproduce

1. Abre FIRMATH empaquetado (`winapp run …\win-x64`), con cualquier tema.
2. Ve a Ajustes desde la barra lateral.
3. Pulsa con el ratón, unos 4 s entre cada uno: Oscuro, Claro, Oscuro, Como Windows, Claro.
4. La app se cierra casi siempre antes de terminar la secuencia. Pasa igual con clics reales del ratón que con UI Automation.

Bajo `winapp run --debug-output` falla con menos frecuencia, pero también falla.

## Lo que se sabe

- **Excepción:** `0xC000027B` (excepción guardada de WinRT), fail-fast en `Microsoft.UI.Xaml.dll` 3.3.0.0 (WinAppSDK 2.6.5), desplazamiento `0x3d1699`. Antes aparecen `0x8001010D` (RPC_E_CANTCALLOUT_ININPUTSYNCCALL) y `E_INVALIDARG`.
- **Origen nativo:** la pila sale de `combase!RoReportFailedDelegate`: un delegado que XAML invoca desde el dispatcher (`CoreMessagingXP`), dentro de un `user32!SendMessageW`, devuelve error. No hay ninguna excepción administrada en ese momento. Se comprobó con `AppDomain.FirstChanceException`.
- **Pista falsa:** el triage de winapp muestra un `ArgumentOutOfRangeException` en `WinRT.TypeNameSupport.ParseGenericTypeName`. No es el cierre: es del arranque, de `DisplayArea.FindAll()` en `EstadoDeLaVentana.Monitores()`. Ver el issue 11.
- **Descartado:** cambiar estas cosas no evita el cierre:
  - quitar los recursos `NavigationView*` redefinidos;
  - `PaneDisplayMode="Left"` en vez de `Auto`;
  - no marcar `SelectedItem`;
  - no recorrer el árbol visual para el punto de referencia;
  - no usar `Tag` con un enum;
  - diferir `AlCambiarElTema` con el dispatcher;
  - no usar `PapelMicaBackdrop`, solo `MicaBackdrop`;
  - mantener vivos los `XamlControlsResources` reemplazados;
  - no volver a aplicar el mismo tema.
- **Sospecha:** la combinación de la `NavigationView` con lo que hace `MainWindow.AplicarTema`:
  - `PaletaDelTema.Aplicar` reemplaza `ThemeDictionaries` y `XamlControlsResources` (`RenovarFluent`);
  - `Refrescar` pasa `RequestedTheme` por el modo contrario.

## Siguiente paso

- Abrir el volcado con WinDbg y símbolos públicos de Microsoft. Leer la excepción guardada (`!pde.dse` o `.exr -1` y la pila de `STOWED_EXCEPTION_INFORMATION_V2`) para saber qué delegado falla y con qué HRESULT original. Los volcados de las pruebas quedan en `%TEMP%\winapp-dumps\crash-*.dmp`. En el equipo del ticket 05 no se pudo: la descarga de WinDbg y del paquete `Microsoft.Debugging.Platform.DbgEng` falló por la red.
- Probar a cambiar el tema sin reemplazar `XamlControlsResources` en caliente, por ejemplo con pinceles de acento propios por tema.

## Criterios de aceptación

- [ ] Se conoce la causa: el delegado que falla y su HRESULT original.
- [ ] Cambiar de tema 20 veces seguidas, en cualquier orden y en cualquier pantalla con la barra lateral, no cierra la app.
- [ ] Cambiar el acento o el modo claro/oscuro de Windows con Como Windows tampoco la cierra.
- [ ] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

**Estado: abierto, fallo conocido.** Por instrucción del coordinador, el cierre al cambiar entre Como Windows y Papel/Papel nocturno, en cualquier sentido, queda como fallo conocido y no se sigue investigando aquí. Enlace en GitHub: athendat/firmath#2 (no se ha tocado GitHub desde este worktree).

Lo que se probó en la rama `worktree-agent-a1c65fb00f24fc621`, sin dejar cambios en el commit:

- **Hipótesis A (aplicar el tema fuera de la llamada de entrada con `DispatcherQueue.TryEnqueue(Low)`):** no funciona. Con el paquete desplegado desde el worktree, la app se cerró tras el segundo cambio (Como Windows → Oscuro), en la prueba de clics reales.
- **Causa observada en el registro de la app** (`LocalState\debug-a4f2.log`): antes del cierre aparecen repetidas excepciones `ArgumentException: The parameter is incorrect` (E_INVALIDARG) en `ISystemBackdropOverrides.OnDefaultSystemBackdropConfigurationChanged`, que se disparan al cambiar `SystemBackdrop` entre `MicaBackdrop` y `PapelMicaBackdrop`. `PapelMicaBackdrop.AplicarTema` además desconecta y vuelve a conectar un `MicaController` en cada cambio. Es una pista, no la causa del HRESULT original: no se pudo leer el volcado (ver «Siguiente paso»).
- **Hipótesis B (no renovar `XamlControlsResources` salvo cambio de acento, como último paso):** se implementó, pero se revirtió antes de probarla por la instrucción del coordinador. No hay resultado.
- **Cambios revertidos:** `App.xaml.cs`, `MainWindow.xaml.cs`, `Servicios/PaletaDelTema.cs` y `Servicios/ServicioDeTema.cs` vuelven a `HEAD`. El commit de este ticket no contiene ningún cambio del issue 10.
- **Prueba de 20 cambios:** no se llegó a completar con ningún build válido para el criterio; la cifra registrada es de la hipótesis A (2 cambios, cierre).

Criterios: ninguno cumplido. La casilla de la causa exacta queda sin marcar.
