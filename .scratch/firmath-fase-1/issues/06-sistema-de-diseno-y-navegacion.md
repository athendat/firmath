# 06: Sistema de diseño y armazón de navegación en WinUI y MAUI

**What to build:** Las dos apps arrancan en una Mesa vacía, con el aspecto FIRMATH en tema claro u oscuro según el sistema. La navegación por ViewModel queda lista para las pantallas siguientes. Puede hacerse en paralelo con los tickets 02 a 05. Spec: Presentation, Windows.Common y WinUI, MAUI.

**Blocked by:** 01

**Status:** resolved

- [ ] ResourceDictionary claro ("Papel") y oscuro ("Papel nocturno") en cada app, con los tokens del sistema de diseño y sus mismos nombres: color, espaciado, sombra y duraciones.
- [ ] WinUI:
  - recursos de tema de Fluent redefinidos con los tokens (el color de acento pasa a ser tinta);
  - radios Fluent: 4 px en controles y 8 px en superficies;
  - Mica teñido con papel (opacidad aproximada de 0,85), con papel liso en Windows 10;
  - barra de título propia con "FIRMATH" en Fraunces;
  - Segoe UI Variable para la interfaz y Segoe Fluent Icons.
- [ ] MAUI: radios 6 y 8, fuente del sistema para la interfaz y Fraunces para los títulos.
- [ ] Fraunces, Caveat, Nothing You Could Do y Reenie Beanie (todas OFL) se incluyen en las dos apps.
- [ ] Presentation define `INavigationService` (`NavigateTo<TViewModel>(parámetro)`, pila de una sola rama, volver a la Mesa) e `IThemeService` (Claro, Oscuro o Del sistema). WinUI los implementa con `Frame` y MAUI con Shell sin pestañas.
- [ ] Hay una MesaViewModel mínima con su vista en cada app.
- [ ] Prueba S3: la navegación de la pila (avanzar y vaciar hasta la Mesa) con un `INavigationService` simulado.
- [ ] Las animaciones respetan la reducción de movimiento del sistema.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: d62f588 Fusiona ticket 06: sistema de diseño y navegación. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
