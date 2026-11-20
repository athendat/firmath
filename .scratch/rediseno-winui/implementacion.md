# Instrucciones para `/implement-spec .scratch/rediseno-winui`

Rediseño de las pantallas de Windows (WinUI 3), etapa 1. MAUI queda para la etapa 2.

## Fuentes que el revisor y cada agente deben leer

- Spec: `.scratch/rediseno-winui/spec.md`.
- Tickets: `.scratch/rediseno-winui/issues/01-…09-…md`. Cada uno trae sus criterios de aceptación y su "Blocked by".
- ADR 0004 (barra lateral en Windows) y los ADR 0001–0003.
- `GLOSSARY.md`, sección Interfaz: Tema, Papel, Papel nocturno, Como Windows. "Apariencia" es solo la de la firma.
- Diseño de referencia: el lienzo "FIRMATH — Pantallas" (https://claude.ai/artifact/Vvkowhq6tFrJzN9916CvyG), 11 pantallas. Se lee con la herramienta Artifact (`read` con `paths` `project/<Pantalla>.dc.html`). También está exportado en `C:\Users\lazaro\Downloads\FIRMATH — Pantallas.html`, comprimido en dos niveles. La hoja "Estados de error" es la fuente de los textos de error.

## Modelos y orden

Los agentes van **uno a uno, en este orden**, cada uno en su propio worktree. No se lanza el siguiente hasta que el anterior esté revisado y fusionado.

| Orden | Ticket | Modelo |
|---|---|---|
| 1 | 01 Ventana maximizada que recuerda su estado | Sonnet 5.5 |
| 2 | 02 Splash dentro de la ventana principal | Opus 5.5 |
| 3 | 03 "Del sistema" pasa a "Como Windows", con control segmentado | Sonnet 5.5 |
| 4 | 04 Aspecto nativo de Como Windows | Opus 5.5 |
| 5 | 05 Barra lateral con los cuatro destinos | Opus 5.5 |
| 6 | 06 Tarjeta del certificado al pie de la barra | Haiku 5.5 |
| 7 | 07 Mesa según el diseño | Sonnet 5.5 |
| 8 | 08 Ajustes según el diseño | Haiku 5.5 |
| 9 | 09 Errores con botón de salida | Sonnet 5.5 |

## Ciclo por ticket

1. **Lanzar el implementador** con el modelo de la tabla, `isolation: worktree`, partiendo de `main` actualizado. Su prompt incluye:
   - La ruta del ticket y del spec.
   - Los ADR y el glosario.
   - "Commit en la rama del worktree, sin push ni merge".
   - Las líneas de atribución del commit.
2. **Revisar (Opus, sesión principal)**:
   - Leer el diff completo y contrastarlo con el ticket (cada criterio de aceptación), el spec, los ADR, el glosario y las decisiones de esta entrevista.
   - Ejecutar el build x64 de la app WinUI (`dotnet build src/Firmath.App.WinUI/Firmath.App.WinUI.csproj -p:Platform=x64`), que debe dar 0 errores y 0 advertencias.
   - Ejecutar cada proyecto de `tests/*/*.Tests.csproj`, que debe pasar entero.
3. **Corregir si hace falta**: si algo falla, falta o no coincide, lanzar un agente de corrección en **Haiku 5.5** en el mismo worktree, con cada detalle a corregir, y volver a revisar. Si una corrección de Haiku falla la revisión dos veces, preguntar al usuario antes de subir de modelo.
4. **Fusionar** en `main` con `--no-ff` solo lo que pasa la revisión. Marcar el ticket con `Status: done` y anotar el commit en `## Comments`. No hacer push salvo que el usuario lo pida.
5. Pasar al siguiente ticket.

## Avisos para los agentes

- **Verificación visual** (tickets 02 y 04, y en general cualquier cambio visual): hay que desplegar con una disposición que incluya `Assets/`, es decir, ejecutarla desde Visual Studio o con el MSIX de `tools/instalador-windows/Publicar-FIRMATH.ps1`. Registrar a mano la salida de `dotnet build` (`Add-AppxPackage -Register …\win-x64\AppxManifest.xml`) deja fuera `Assets/`: el logo y las fuentes Fraunces no aparecen.
- **Paquetes instalados**: estamos en desarrollo. Se puede desinstalar, registrar o reemplazar cualquier paquete de FIRMATH del equipo para probar, también el firmado `ATHENDAT.FIRMATH 0.1.0.0`. Antes, copia fuera del repo el `LocalState` que haga falta conservar.
- **Desplegar para probar**: la herramienta de desarrollo es la CLI `winapp` (ver `README.md`, "Desplegar para probar en Windows"): `dotnet build src/Firmath.App.WinUI -c Debug -p:Platform=x64` y después `winapp run src/Firmath.App.WinUI/bin/x64/Debug/net10.0-windows10.0.19041.0/win-x64 --detach`. El paquete firmado `ATHENDAT.FIRMATH` no convive con el de desarrollo, porque los dos declaran el mismo CLSID del menú del Explorador (`0x80073CF6` / `0x800700C1`). Si está instalado, se desinstala primero: `Get-AppxPackage ATHENDAT.FIRMATH | Remove-AppxPackage -PreserveApplicationData`. Comprueba que se ven el logo y las fuentes; si falta `Assets/`, usa Visual Studio o el MSIX de `Publicar-FIRMATH.ps1`.
- **Pruebas de interfaz a la vista**: el agente que cambia la interfaz abre la app delante del usuario, la recorre (con UI Automation o como prefiera) y comprueba el cambio. Las capturas son solo de la ventana de FIRMATH, por su HWND, nunca del escritorio entero, y se guardan fuera del repo. Al terminar se cierra la app.
- **Certificado personal**: no usar nunca el certificado personal `.p12` de Descargas, ni en el repo ni en las pruebas.
- **Ventanas emergentes**: el repo prohíbe mostrar errores en ventanas emergentes, y una prueba lo comprueba.
- **Acento redefinido**: hoy `App.xaml` redefine las claves `SystemAccentColor*` con la tinta de FIRMATH. El ticket 04 lo limita a Papel y Papel nocturno y crea una clave de marca propia.
- **Splash actual**: el splash que hay en `main` (una ventana propia `PantallaDeBienvenida` de 520×320) y el cambio de `App.xaml.cs` (mínimo de 2 s y maximizar) son provisionales. Los sustituyen los tickets 01 y 02.
