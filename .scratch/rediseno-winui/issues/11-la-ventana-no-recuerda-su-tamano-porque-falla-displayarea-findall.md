# 11: La ventana no recuerda su tamaño porque falla DisplayArea.FindAll

Spec: `.scratch/rediseno-winui/spec.md` (historias 12–15). Ticket 01.

**What to fix:** Al arrancar, `EstadoDeLaVentana.Monitores()` llama a `DisplayArea.FindAll()` y la proyección de C# lanza `ArgumentOutOfRangeException` en `WinRT.TypeNameSupport.ParseGenericTypeName`. CsWinRT no sabe interpretar el nombre de clase del vector que devuelve WinAppSDK: `CFlat.WinRT.ReadOnlyListToVectorViewAdapter`2[Windowing.DisplayArea,class Microsoft::UI::Windowing::DisplayArea*]`. Falla al crear el contenedor, antes del bucle con índice que ya intenta esquivarlo. `ColocarSegunGuardado` atrapa la excepción y la ventana se maximiza siempre: nunca vuelve con el tamaño y la posición guardados.

**Blocked by:** None.

**Status:** done

## Cómo se reproduce

1. Abre FIRMATH, restaura la ventana a un tamaño menor y ciérrala.
2. Vuelve a abrirla: aparece maximizada.
3. Con un manejador de `AppDomain.CurrentDomain.FirstChanceException` se ve la excepción, con esta pila: `DisplayArea.FindAll` ← `EstadoDeLaVentana.Monitores` ← `ColocarSegunGuardado` ← `App.AplicarAjustesDeLaVentana`.

Lo encontró el ticket 05 al investigar el issue 10. No se ha cambiado nada.

## Criterios de aceptación

- [x] Los monitores se obtienen sin `DisplayArea.FindAll()`, por ejemplo con `EnumDisplayMonitors` y `GetMonitorInfo` de Win32, o con otra llamada que la proyección sepa convertir.
- [x] La ventana vuelve con el tamaño y la posición guardados. Si estaba maximizada, vuelve maximizada.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

Enlace en GitHub: athendat/firmath#3 (no se ha tocado GitHub desde este worktree).

**Cambio:** en `src/Firmath.App.WinUI/Servicios/EstadoDeLaVentana.cs`, `Monitores()` ya no llama a `DisplayArea.FindAll()`. Enumera los HMONITOR con `EnumDisplayMonitors` (`LibraryImport`, con puntero `delegate* unmanaged` a un callback `[UnmanagedCallersOnly]`), y para cada uno toma `DisplayArea.GetFromDisplayId(Win32Interop.GetDisplayIdFromMonitor(hmonitor))`. Se mantienen `MonitorEnDip` y el `try/catch` que maximiza si falla. Si `EnumDisplayMonitors` devuelve error, la lista queda vacía y la ventana se maximiza.

**Verificación en la app (build final, paquete del worktree, escala 125 %):**

1. Ventana reducida a 900×620 px en (60, 60) y cerrada: `ajustes.json` guarda `Rectangulo` 720×496 DIP en (48, 48), `Maximizada: false`.
2. Reabierta: vuelve a 900×620 px en (60, 60).
3. Maximizada y cerrada: `ajustes.json` guarda `Maximizada: true`. Reabierta: vuelve maximizada (1938×1158 px en (-9, -9), como la maximizada de Windows).

**Build y pruebas:** `dotnet build src/Firmath.App.WinUI ... -p:Platform=x64`: 0 errores, 0 advertencias. `dotnet build src/Firmath.App.Maui -f net11.0-android -c Debug`: correcto. `dotnet test`: Core 111/111, Infrastructure 54/54, Pdf.Contract 144/144, Presentation 288/288, Windows.Common 29/29.

No se hicieron capturas de esta prueba (se comprobó con el tamaño de la ventana y el JSON).
