# Tres temas: Claro, Oscuro y Sistema

Sustituye al [ADR 0007](0007-sin-modo-oscuro-en-1-0.md), que quitó el modo oscuro de la 1.0 (#35). Desde entonces la rama solo ofrece temas claros: «Claro» (Papel) y, según la plataforma, «Como Windows» o «Del sistema», que muestran Papel. El ADR 0007 los quitó por el cierre de la app al cambiar de tema (#2), por el contraste de la vista previa en oscuro (#34) y porque el diseño inicial solo definía el tema claro.

Los dos primeros motivos se resuelven ahora. El cierre venía del sistema de temas anterior, que repintaba la app recargando diccionarios; la prueba desechable del 2026-12-03 cambió el tema 120 veces con una sola asignación del interruptor, sin cerrar la app. La vista previa (#34) se resuelve tratando el papel como papel real, que se ve siempre claro.

FIRMATH ofrece tres temas, con el mismo nombre en Windows y en Android, en la sección «Tema» de Ajustes:

- **Claro**: la paleta Papel.
- **Oscuro**: la paleta Papel nocturno, con las mismas claves de color que Papel.
- **Sistema**: Papel o Papel nocturno, según el esquema del sistema. Cambia sola cuando el sistema cambia, también con la app abierta. Es el predeterminado, en las dos plataformas. Antes, los dos arrancaban en Papel.

Cambiar de tema se aplica al momento y nunca cierra la app.

Se toma el principio de la web (`prefers-color-scheme` con variables CSS): cada token de color se define una vez por esquema, la app solo decide qué esquema está activo con un interruptor por plataforma, y «Sistema» sigue al sistema con el mecanismo nativo, sin código propio.

- **Windows**: `ThemeDictionaries` con `Light` → `Papel.xaml` y `Dark` → `PapelNocturno.xaml`. El interruptor es `RequestedTheme` del elemento raíz de la ventana principal: `Light`, `Dark` o `Default` (Sistema).
- **Android**: `Temas/Papel.xaml` y `Temas/PapelNocturno.xaml`, que no se fusionan en los recursos de la app. La extensión `{t:Token clave}` devuelve un `AppThemeBinding` con los dos valores. El interruptor es `Application.UserAppTheme`: `Light`, `Dark` o `Unspecified` (Sistema).

Lo que no puede enlazarse con un token reacciona al cambio por código, y solo en estos casos. En Windows, el Mica teñido, el tema de la barra de título y el tinte de la imagen del crédito del splash se actualizan al cambiar `ActualThemeChanged` de la raíz. En Android, `BarrasDelSistema` repinta las barras del sistema al cambiar `Application.RequestedThemeChanged`. La pantalla de inicio nativa de Android tiene recursos `values-night` y sigue el modo del teléfono, no el tema elegido, porque se pinta antes de que la app lea los ajustes.

### Papel real, siempre claro

La hoja del PDF, la vista previa de la firma, el lienzo donde se dibuja la firma y la apariencia estampada son papel real y se ven claros en los dos temas. Lo que va sobre esa hoja (el recuadro de colocación, las marcas de firmas existentes y sus etiquetas) usa también la paleta clara.

- **Windows**: el elemento de papel lleva `RequestedTheme="Light"` (por ejemplo, `ColocarPage`, `FirmadoPage` y `CrearFirmaPage`). Es la única excepción a la regla de abajo, y `RecursosXamlDeWinUiTests` la comprueba.
- **Android**: los colores del papel usan `{t:TokenClaro}` o `Tokens.ColorClaro`, que devuelven siempre el valor de Papel.

Queda prohibido:

- Recuperar la arquitectura de temas anterior a #35: `ServicioDeTema`, `PaletaDelTema`, `AcentoDeTinta.xaml` y `Refrescar()`.
- Añadir, quitar o sustituir diccionarios de recursos con la app abierta.
- Forzar el repintado pasando por el tema contrario, recargando páginas o reemplazando `XamlControlsResources`.
- Asignar `RequestedTheme` en vistas, salvo el papel real descrito arriba. El tema se decide solo en la raíz de la ventana.
- Colores que dependan de código que alguien tenga que llamar al cambiar de tema, salvo las excepciones de arriba (barras del sistema, tinte del Mica y del splash).
- Que «Sistema» adopte el aspecto nativo de la plataforma: sin color de acento del usuario, sin Mica sin tinte y sin Material You. Los colores de FIRMATH son siempre los de Papel o Papel nocturno.

Fuera de alcance: rediseñar la paleta oscura (se usan los valores de Papel nocturno que ya existieron) y la app WPF.

## Consequences

- El ADR 0007 queda sustituido y su texto se conserva como registro.
- Ajustes ofrece «Claro», «Oscuro» y «Sistema» en las dos plataformas. «Como Windows» y «Del sistema» desaparecen.
- Al actualizar, un tema guardado «Claro» u «Oscuro» se conserva. «ComoWindows», «DelSistema», un valor desconocido o un archivo de ajustes dañado se leen como Sistema.
- Una instalación nueva, en las dos plataformas, arranca en Sistema y no en Papel.
- En Windows, la barra de título, los menús y los diálogos del sistema también siguen al tema elegido, porque la aplicación ya no fija `RequestedTheme="Light"`.
- Cada color nuevo se define en Papel y en Papel nocturno a la vez. `TemasDeAndroidTests` y `RecursosXamlDeWinUiTests` fallan si las dos paletas no tienen las mismas claves.
- La pantalla de inicio de Android sigue el modo del teléfono, no el tema elegido.
- Los colores en pantalla (el interruptor, el Mica, las barras del sistema y la resolución de tokens) no tienen prueba unitaria: se comprueban a mano con `docs/comprobacion-manual-fase-1.md`.
