# 11: La ventana no recuerda su tamaño porque falla DisplayArea.FindAll

Spec: `.scratch/rediseno-winui/spec.md` (historias 12–15). Ticket 01.

**What to fix:** Al arrancar, `EstadoDeLaVentana.Monitores()` llama a `DisplayArea.FindAll()` y la proyección de C# lanza `ArgumentOutOfRangeException` en `WinRT.TypeNameSupport.ParseGenericTypeName`. CsWinRT no sabe interpretar el nombre de clase del vector que devuelve WinAppSDK: `CFlat.WinRT.ReadOnlyListToVectorViewAdapter`2[Windowing.DisplayArea,class Microsoft::UI::Windowing::DisplayArea*]`. Falla al crear el contenedor, antes del bucle con índice que ya intenta esquivarlo. `ColocarSegunGuardado` atrapa la excepción y la ventana se maximiza siempre: nunca vuelve con el tamaño y la posición guardados.

**Blocked by:** None.

**Status:** needs-triage

## Cómo se reproduce

1. Abre FIRMATH, restaura la ventana a un tamaño menor y ciérrala.
2. Vuelve a abrirla: aparece maximizada.
3. Con un manejador de `AppDomain.CurrentDomain.FirstChanceException` se ve la excepción, con esta pila: `DisplayArea.FindAll` ← `EstadoDeLaVentana.Monitores` ← `ColocarSegunGuardado` ← `App.AplicarAjustesDeLaVentana`.

Lo encontró el ticket 05 al investigar el issue 10. No se ha cambiado nada.

## Criterios de aceptación

- [ ] Los monitores se obtienen sin `DisplayArea.FindAll()`, por ejemplo con `EnumDisplayMonitors` y `GetMonitorInfo` de Win32, o con otra llamada que la proyección sepa convertir.
- [ ] La ventana vuelve con el tamaño y la posición guardados. Si estaba maximizada, vuelve maximizada.
- [ ] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
