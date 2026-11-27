# Rediseño de las pantallas de Android (MAUI), etapa 2: preparación

Status: needs-info

Este archivo reúne lo que hay que saber y decidir antes de la entrevista. De la entrevista saldrán `spec.md`, `issues/NN-*.md` e `implementacion.md`, igual que en `.scratch/rediseno-winui/`. La etapa 1 está cerrada y publicada como 0.2.0.

## Punto de partida

- **Diseño de referencia:** el lienzo "FIRMATH — Pantallas" (https://claude.ai/artifact/Vvkowhq6tFrJzN9916CvyG) tiene **solo pantallas de escritorio** de 1280×800: 11 pantallas más la hoja "Estados de error". No hay ninguna de móvil. El sistema de diseño está en https://claude.ai/code/artifact/582c0688-0d15-4075-bba4-0f57ee604d39.
- **App MAUI hoy** (`src/Firmath.App.Maui`):
  - Navegación: un `Shell` sin pestañas ni menú lateral. La Mesa es la raíz, y `NavegacionConShell` apila las demás pantallas encima. Es la historia 17 de la fase 1, que en Android sigue vigente (ADR 0004).
  - Mesa: tiene el engranaje de Ajustes, "Firmados hace poco" y, al pie, "¿Recibiste un PDF firmado?".
  - Temas: Papel y Papel nocturno (`Temas/Papel.xaml`, `PapelNocturno.xaml`, `Tokens.xaml`). El tercer valor se llama "Del sistema" en Android (`TemaDelSistemaAndroidTexto`) y en el código es `Tema.ComoWindows`.
  - Splash: el de MAUI (`Resources/Splash/splash.svg`), sin crédito de ATHENDAT.
  - Pantallas: Aceptación, Bienvenida, Importar certificado, Crear mi firma, Mesa, Colocar (con hoja inferior), Confirmar, Firmado, Verificar, Mis certificados y Ajustes.
- **Presentation es común:** cualquier cambio en los ViewModels, en la navegación (destinos de primer nivel, visibilidad de la barra) o en la tabla de errores afecta a las dos apps.

## Deuda que la etapa 1 dejó para la etapa 2

La sacó la revisión de código final (ver "Further Notes" en `.scratch/rediseno-winui/spec.md`):

- `MesaViewModel` lleva medidas de Windows (`AltoDeFila = 56`, `AltoDeLaZona` 280/420). Pasan a recursos XAML de WinUI, y el ViewModel queda solo con `HayRecientes`. Las pruebas de `RecientesTests` comprueban el estado.
- En Importar se lee "oelige el archivo", sin espacio.

## Decisiones tomadas (2026-11-26)

- **Diseño:** primero se dibujan las pantallas de Android en el lienzo "FIRMATH — Pantallas", y el spec se escribe a partir de ellas.
- **Navegación:** barra inferior Material 3 con Firmar, Verificar, Mis certificados y Ajustes. Se oculta en la configuración inicial y en el flujo de firma, como la barra lateral de Windows. Hará falta una ADR para Android.
- **Tema:** no hay tema nativo. El tercero sigue eligiendo Papel o Papel nocturno según el modo noche, como hoy.
- **Alcance:** navegación, splash con crédito, Mesa, Ajustes y errores con botón de salida, todo según el diseño.
- **Tarjeta del certificado:** va compacta arriba en la Mesa, encima de "Firmar un documento", y lleva a Mis certificados. Avisa de "vence pronto" y de "sin certificado". Sustituye a la píldora actual.
- **Atrás del sistema:** desde Verificar, Mis certificados o Ajustes vuelve a Firmar. Desde Firmar sale de la app.
- **Splash:** el de Android 12+ muestra el icono. Después viene una pantalla propia con el logo, la palabra FIRMATH y "Desarrollado por ATHENDAT", que dura al menos 2 s y se funde en la app.
- **Nombres del tema:** en Android, "Del sistema". En el código, `Tema.Claro`/`Oscuro`/`ComoWindows` pasan a `Papel`, `PapelNocturno` y `DelSistema` (también `EsClaro`, `ElegirClaroCommand` y sus parejas), y cada plataforma pone su etiqueta: "Como Windows" en Windows, "Del sistema" en Android. Los ajustes guardados con `Claro`, `Oscuro`, `ComoWindows` o `DelSistema` se siguen leyendo. El glosario recoge la diferencia de nombres.
- **Lienzo:** las pantallas de Android (≈360×800) se añaden como una fila nueva en "FIRMATH — Pantallas", debajo de las de escritorio, sin tocar las existentes.
- **Pie de Ajustes (las dos apps):** "FIRMATH {versión}" en una línea y, debajo, "Desarrollado por Athendat" con el isotipo y el enlace a athendat.cu, como en la Bienvenida.
- **Iconos de "Qué necesitas" en la Bienvenida:** usan `tinta-marca` en cualquier tema.
- **Pendientes de código de la etapa 1** (pregunta sin ninguna opción marcada; se toma como "no entran", **por confirmar**):
  - La tabla de errores sigue en `ConfirmarViewModel`.
  - Las medidas siguen en `MesaViewModel`.
  - El límite de 30 s del splash se queda y se copia a Android.
  - "Volver" se queda como desviación acordada.

### Segunda ronda (grilling, 2026-11-26)

- **Glosario:** «Como Windows» (Windows, aspecto nativo) y «Del sistema» (Android, Papel o Papel nocturno según el modo noche) son dos términos distintos, y en el código los dos son el mismo valor `Tema.DelSistema`. Se añaden «Sección» (Firmar, Verificar, Mis certificados, Ajustes) y «Mesa» (la pantalla de la sección Firmar).
- **Barra:** el elemento dice «Certificados» y la pantalla sigue titulándose «Mis certificados».
- **Código:** `INavigationService.BarraLateralVisible` pasa a llamarse `NavegacionPrincipalVisible` y lo usan las dos apps.
- **Pantallas del flujo:** se dibujan como están hoy. Solo cambia que la barra se oculta. El rediseño se limita a navegación, splash, Mesa, Ajustes y errores.
- **Control segmentado:** «Papel | Papel nocturno | Del sistema» en Android y «Papel | Papel nocturno | Como Windows» en Windows. Si no cabe, el texto se parte en dos líneas.
- **Splash:** el del sistema usa siempre el fondo Papel (claro), que es el tema por defecto, con el icono. La pantalla propia sigue el tema efectivo y su fundido siempre se anima. Se deja de usar el azul `#1E2C6E`.
- **Errores:** una franja dentro de la pantalla, arriba del contenido, con icono, título, frase y botón de salida. Los avisos se distinguen de los errores por el color y el icono. Nunca Snackbar ni diálogo.
- **Pantalla ancha:** barra inferior por debajo de 600 dp de ancho y riel lateral con las mismas cuatro secciones a partir de 600 dp.
- **Pendientes de la etapa 1:** quedan fuera, salvo sacar las medidas de `MesaViewModel` a recursos de cada app, que sí entra.
- **Maqueta:** una maqueta HTML hecha por Haiku se descartó y se borró. El diseño de la interfaz lo genera un modelo superior a partir de instrucciones.

### Tercera ronda (grilling, 2026-11-26)

- **ADR 0005:** escrita, en `docs/adr/0005-barra-inferior-en-android.md`.
- **Quién dibuja:** Opus 5.5, en la sesión principal, como una fila nueva del lienzo «FIRMATH — Pantallas» con el sistema de diseño FIRMATH y sin tocar las pantallas de escritorio. Se revisa con el usuario antes del spec.
- **Zona de apertura en Android:** una tarjeta con el botón «Abrir PDF» (no se arrastran archivos). Tiene dos alturas, compacta con recientes y alta sin ellos, en dp y definidas en el XAML de MAUI, no en el ViewModel.
- **Tarjeta «sin certificado»:** abre Importar certificado, que es una pantalla de flujo sin barra. Atrás vuelve a la Mesa.
- **Sin insignia** de «vence pronto» en el icono de Certificados.
- **PDF abierto desde otra app:** va directo al flujo de firma, sin barra. «Firmar otro» vuelve a la Mesa con la barra.
- **Crédito de Athendat:** el mismo isotipo vectorial que en Windows (athendat.cu/favicon.svg), con el color `athendat-marca` y una variante para Papel nocturno. Va en la Bienvenida y en el pie de Ajustes.

### Pantallas de Android en el lienzo (2026-11-26)

- Están dibujadas como tres filas nuevas «Android · …» en «FIRMATH — Pantallas», de A1 a A13, más la Mesa en Papel nocturno (A6b) y en tablet (A6c).
- **Propuesta, pendiente de que el usuario la acepte:** la barra se queda visible en Ajustes, porque es una sección. Se oculta solo mientras el teclado está abierto, en cualquier sección. «Editar mi firma» abre Crear mi firma sin barra.

### Revisión de las pantallas por el usuario (2026-11-26)

- **Etiquetas del tema:** «Claro | Oscuro | Del sistema». Esto sustituye a «Papel | Papel nocturno» de la segunda ronda.
- **Valores por defecto:** sello de tiempo activado, recordar colocación activado y comprobar en línea desactivado. `AjustesDeUsuario.Predeterminados` ya los tiene así, no hay que cambiar nada.
- **Splash del sistema (A1):** se quita del diseño.
- **Fidelidad:** A2–A5 y A7–A12 siguen el diseño actual de la app MAUI. Los botones conservan el estilo FIRMATH (radio 6, 52 de alto, negrita), no redondeados.
- **A3 Bienvenida:** igual que hoy, sin la etiqueta «Bienvenida» y sin «Desarrollado por Athendat».
- **A5 Crear mi firma:** los chips de «Acompaña tu firma con» van sin casilla; el marcado se ve por el relleno y el borde.
- **A6 Mesa:** se mantiene el diseño nuevo, con el botón en el estilo FIRMATH.
- **Barra inferior:** el icono de la sección elegida va relleno, con papel nocturno en el tema claro y papel en el oscuro.
- **A7 Colocar:** diseño actual, con botones de primera y última página y sin «Cancelar».
- **A8 Confirmar:** diseño actual, sin «Cancelar».
- **A9 Firmado:** diseño actual tal cual.
- **A10 Verificar, A11 Mis certificados y A12 Ajustes:** diseño actual, sin el botón Atrás, porque tienen la barra inferior.
- **A12 Ajustes:** con «Acerca de». Debajo, «Editar mi firma» como hoy y, en la línea siguiente, «FIRMATH {versión} desarrollada por» con el isotipo y el enlace de Athendat.
- **Fallo encontrado:** en Android la versión del pie está escrita a mano. `MovilVerificar_VersionResto` dice « 1.0 de ATHENDAT · firmath.cu». Debe salir la versión real.
- **Cabecera de A4 y A5:** el usuario editó A4 en el lienzo y puso la etapa junto al botón Atrás, alineada a la izquierda. Se aplicó también en A5.

### Regla para la implementación (2026-11-26)

- Las pantallas que se conservan **no se tocan ni se rediseñan**. Solo llevan los ajustes pequeños acordados:
  - A3 Bienvenida: sin la etiqueta «Bienvenida» ni el crédito.
  - A4 y A5: la etapa en la cabecera, junto a Atrás.
  - A5: chips sin casilla.
  - A7: primera y última página, y sin «Cancelar».
  - A8: sin «Cancelar».
  - A10, A11 y A12: sin Atrás.
  - A12: etiquetas del tema y pie nuevo.
- Lo nuevo de verdad es la Mesa (A6), la barra inferior y el riel, y el splash propio (A2).
- Los tickets y las instrucciones a los agentes deben decirlo de forma explícita: no cambiar estilos, espaciados ni la estructura de esas pantallas.

### Últimas decisiones (2026-11-26)

- **Código del tema:** se quedan `Tema.Claro` y `Tema.Oscuro`; solo `Tema.ComoWindows` pasa a `Tema.DelSistema`, con `EsComoWindows` y `ElegirComoWindowsCommand` como `EsDelSistema` y `ElegirDelSistemaCommand`. Esto sustituye al renombrado completo de la segunda ronda. El glosario recoge que Papel y Papel nocturno se muestran como «Claro» y «Oscuro».
- **Franjas de error:** llevan icono, ✕ en un círculo para los errores y ⚠ en un triángulo para los avisos. Es un cambio del estilo compartido `aviso-de-error`.
- **Barra en Ajustes:** sigue visible. Se oculta mientras el teclado está abierto, en cualquier sección. Ya está en la ADR 0005.

### Arranque de Android (2026-11-27, durante la implementación)

- El usuario elige **no tener pantalla de arranque propia**. El crédito «Desarrollado por ATHENDAT» va en el splash del sistema como imagen de marca (`windowSplashScreenBrandingImage`, Android 12 o posterior), como en otras apps.
- Acepta lo que se pierde: no hay crédito antes de Android 12; el splash sigue el modo noche del teléfono y no el tema de Ajustes; no hay indicador a los 3 s ni error a los 30 s en el splash (el error va dentro de la app); el fundido es el del sistema. El mínimo de 2 s se mantiene con AndroidX SplashScreen.
- Esto sustituye la decisión de «Splash» de la primera ronda. Se actualizaron el spec (historias 35–43 y la sección Arranque) y el ticket 10.

### Icono elegido de la barra (2026-11-27, durante la implementación)

- En el tema claro, el icono relleno de la sección elegida pasa de papel nocturno (#14161F, que se ve negro) a tinta (#1E2C6E), el mismo azul del texto elegido. En el tema oscuro sigue en papel. Sustituye la decisión de «Barra inferior» de la revisión de las pantallas.

### Ajustes sin título en Android (2026-11-27, durante la implementación)

- El usuario pide quitar el título «Ajustes» de A12 en Android: la barra inferior ya marca la sección. Es un ajuste más de A12, además de «sin Atrás», y matiza la historia 44 («se vean igual que hoy») solo en esto.
- Se quita también la fila vacía de 56 dp que quedó al quitar Atrás. Sin ella y sin título, el contenido empieza a 16 dp del borde, como en la Mesa, la otra sección sin título. Verificar y Mis certificados conservan su cabecera y su título.
- WinUI no cambia: su página de Ajustes sigue con el título, y `AjustesViewModel.Titulo` se queda porque lo usa.

## Abrir PDF en la Mesa: tarjeta con acción (2026-11-27)

El usuario eligió la opción 3 de la comparación (artefacto «Abrir PDF en la Mesa»), tras probar la 1 (botón ancho). La zona punteada de 184/300 dp del lienzo A6 se sustituye por una tarjeta del mismo lenguaje que la del certificado, con borde de tinta, el icono del documento en un cuadro relleno de tinta, «Abrir PDF» y la pista «También desde cualquier app: Compartir → FIRMATH». Toda la tarjeta abre el PDF; sin chevron. Motivo: el borde punteado imita el arrastrar y soltar de escritorio, que en el teléfono no existe, y la zona ocupaba media pantalla sin recientes.

El usuario aplicó la misma tarjeta a «Importa tu certificado» (icono de certificado) y a la pestaña Imagen de «Crea tu firma» (icono de cámara), en lugar de sus zonas punteadas; el resto de ambas pantallas no cambia.

## Siguientes pasos

1. Dibujar en el lienzo las pantallas de Android con estas decisiones: Bienvenida, Importar certificado, Crear mi firma, Mesa, Colocar, Confirmar, Firmado, Verificar, Mis certificados, Ajustes, Estados de error y el splash.
2. Revisar las pantallas con el usuario.
3. Escribir la ADR 0005 (barra inferior en Android), actualizar el glosario y escribir `spec.md`, los tickets e `implementacion.md`.

## Preguntas para la entrevista

### Alcance y diseño

1. **¿De dónde sale el diseño móvil?** Puede salir de añadir al lienzo las pantallas de Android antes del spec, o de adaptar el diseño de escritorio por entrevista, como en la etapa 1, sin pantallas móviles dibujadas.
2. **¿Qué abarca la etapa 2?** Las candidatas son la navegación, el tema nativo, el splash con crédito, y los retoques de Mesa, Ajustes y errores. ¿Todo, o una parte?
3. **¿Entra iOS?** El proyecto tiene `Platforms/iOS`, pero la fase 1 solo cubre Android.

### Navegación (ADR 0004 deja la decisión a Android)

4. ¿Barra de navegación inferior (Material 3) con Firmar, Verificar, Mis certificados y Ajustes? ¿O se queda la Mesa como raíz única con accesos, como hoy?
5. Si hay barra inferior: ¿se oculta en la configuración inicial y en el flujo de firma, como en Windows? ¿Dónde va la tarjeta del certificado predeterminado: en la Mesa, en Mis certificados o arriba?
6. ¿Qué hace el botón Atrás del sistema desde un destino de primer nivel que no es Firmar? ¿Vuelve a Firmar o sale de la app?

### Tema

7. ¿Hay un tema nativo de Android, equivalente a Como Windows (Material You, colores dinámicos del fondo de pantalla en Android 12+)? ¿O el tercer tema sigue siendo Papel o Papel nocturno según el modo noche?
8. ¿Cómo se llama ese tercer tema en Android: "Del sistema", "Como Android", otro nombre? El glosario tiene que recoger la excepción.
9. ¿Se renombran en el código `Tema.Claro`/`Tema.Oscuro`/`Tema.ComoWindows` (y `EsClaro`, `ElegirClaroCommand`…) a Papel, Papel nocturno y un nombre neutral, ahora que el valor lo comparten dos plataformas? (Pendiente 2 de la etapa 1.)

### Arranque

10. ¿Splash propio con el logo y "Desarrollado por ATHENDAT" (mínimo de 2 s, como en Windows)? ¿O la API de splash de Android 12+, que limita el contenido a un icono y una marca?

### Pantallas

11. Mesa: ¿se aplica la línea de paso "Paso 1 de 3 · Abre el PDF", el enlace a Verificar junto al título y las filas de recientes con "Página N / Sin firma visible"?
12. Ajustes: ¿control segmentado para el tema? ¿Pie con "Editar mi firma" y la versión? ¿Lleva el crédito de Athendat con isotipo? (Pendiente 1 de la etapa 1.)
13. Errores: ¿título, frase y botón de salida, como en Windows? ¿Como franja dentro de la pantalla, sin ventana emergente?

### Pendientes de la etapa 1 que afectan a las dos apps

14. ¿Se saca la tabla de estados de error de `ConfirmarViewModel` a un tipo propio? (Pendiente 6.)
15. ¿El límite de 30 s del splash de Windows se queda? ¿Se copia a Android? (Pendiente 4.)
16. ¿Se queda "Volver" en Verificar y Mis certificados cuando la barra está oculta? (Pendiente 3.)
17. ¿Los iconos de "Qué necesitas" en la Bienvenida usan `tinta` o `tinta-marca`? (Pendiente 5.)

## Comments
