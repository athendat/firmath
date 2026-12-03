# Tres temas: Claro, Oscuro y Sistema (#2)

Fecha: 2026-12-03. Rama base: `fix/2-cierre-al-cambiar-tema` (`6c56908`), que no tiene sistema de temas y es siempre Papel claro.

## Intención

Ajustes ofrece tres temas en Windows y en Android: **Claro** (Papel), **Oscuro** (Papel nocturno) y **Sistema** (uno u otro según el esquema claro/oscuro del sistema). El cambio se aplica en caliente, también cuando el sistema cambia de esquema con la app abierta.

El motivo: el sistema de temas anterior cerraba la app al cambiar de tema (#2) y se quitó entero (#35, ADR 0007). El usuario quiere recuperar el modo oscuro, pero hecho de cero y con la filosofía de la web (`prefers-color-scheme` + variables CSS): cada token se define una vez por esquema, la app solo elige qué esquema está activo, y «Sistema» sigue al sistema sin código propio.

## Objetivos

- Tres opciones en Ajustes, en las dos plataformas, con el mismo nombre y el mismo significado.
- Un solo interruptor por plataforma: una propiedad que decide el esquema activo. Nada más cambia al cambiar de tema.
- Los tokens de color viven en un sitio por esquema, con las mismas claves en los dos.
- Cambiar de tema no cierra la app.

## Fuera de alcance

- El aspecto Fluent de Windows («Como Windows»): no vuelve. Sin acento del usuario y sin Mica sin tinte.
- Rediseñar la paleta oscura: se toman los valores de Papel nocturno del historial (`658c49c^1`).
- La app WPF (`Firmath.App.Wpf`).

## Lo que haría de esto un fracaso

- Recuperar la arquitectura anterior a #35 (`ServicioDeTema`, `PaletaDelTema`, `AcentoDeTinta.xaml`, `Refrescar()`).
- Sustituir, añadir o quitar diccionarios de recursos con la app abierta.
- Forzar el repintado pasando por el tema contrario, recargando páginas o reemplazando `XamlControlsResources`.
- Que un color dependa de código que alguien tiene que acordarse de llamar al cambiar de tema, salvo las excepciones listadas abajo (lienzos y elementos nativos).

## Restricciones

- Windows App SDK / WinUI 3 y .NET MAUI en Android, con las versiones del repo.
- Identificadores según las convenciones que ya usa el repo; comentarios y XML-doc en español.
- La plantilla de `ToggleSwitch` lee el acento de `generic.xaml`: los `SystemAccentColor*` siguen en `App.xaml`, antes de crear la ventana. Los valores actuales sirven para los dos esquemas (en oscuro Fluent usa `SystemAccentColorLight2`, que ya es la tinta nocturna `#9FB0F0`).
- `forceDarkAllowed="false"` se queda en Android: la app pinta sus propios colores.

## Vías consideradas

### Windows

1. **Diccionarios de tema + `RequestedTheme` en la raíz (elegida).** `ThemeDictionaries` con `Light` → `Papel.xaml` y `Dark` → `PapelNocturno.xaml`. Las vistas ya usan `ThemeResource` en todas partes. El interruptor es `Raiz.RequestedTheme` (`Light`, `Dark`, `Default`). Es el mecanismo nativo y el equivalente directo de la web.
2. Resolver el esquema del sistema a mano (`UISettings.ColorValuesChanged`) y asignar siempre `Light` u `Dark`. Descartada: duplica lo que `Default` ya hace.

### Android

1. **Extensión de marcado `{t:Token clave}` que devuelve un `AppThemeBinding` (elegida).** Los dos valores de cada token salen de dos paletas con las mismas claves. El interruptor es `Application.UserAppTheme` (`Light`, `Dark`, `Unspecified`). Cuesta tocar una vez las ~200 referencias `DynamicResource` de color.
2. `AppThemeBinding` escrito en cada sitio. Descartada: cada referencia repite los dos valores y los tokens dejan de tener un solo sitio.
3. Mantener `DynamicResource` y sustituir el diccionario al cambiar. Descartada: es cambiar diccionarios en caliente, lo que el usuario pidió evitar.

El usuario eligió la 1 en las dos plataformas.

## Lo medido (prueba desechable, 2026-12-03)

En Windows, con Papel nocturno en `Dark`, sin `RequestedTheme` en `App.xaml`, en Ajustes y con la barra lateral visible. Tandas de 20 cambios disparados por un temporizador, relanzando la app entre tandas:

| Variante | Cambios | Cierres |
|---|---|---|
| Control: doble cambio, como el antiguo `Refrescar()` | 120 | 0 |
| Una sola asignación de `RequestedTheme` | 120 | 0 |
| + cambiar `TintColor` del `MicaController` conectado | 240 | 0 |
| + `MicaController` nuevo en cada cambio | 120 | 0 |
| + `SystemBackdrop` nuevo en cada cambio | 120 | 0 |

Límites: el control no reprodujo el cierre original; el cambio lo disparó un temporizador y no un clic; «Sistema» en vivo no se midió. El parche está en `..\.wip-issue2\spike\spike-tres-temas.patch` (fuera del repo), solo como referencia.

## Diseño

### Común (`Firmath.Presentation`)

- Enum `Tema { Sistema, Claro, Oscuro }`. `AjustesDeUsuario` gana la propiedad `Tema`; el predeterminado es `Sistema`.
- `ArchivoDeAjustes` guarda y lee `Tema`. Al leer: `"Claro"` → Claro, `"Oscuro"` → Oscuro, y cualquier otro valor o la falta de la clave (incluidos `"ComoWindows"` y `"DelSistema"` de versiones anteriores) → Sistema. *(Decisión mía.)*
- Una interfaz pequeña de aplicación del tema (antes se llamaba `IThemeService`), con una sola operación: aplicar un `Tema`. Cada app la implementa asignando su interruptor. No guarda estado ni conoce colores.
- `AjustesViewModel` expone el tema elegido; al cambiarlo, guarda el ajuste y llama a la interfaz. La sección «Tema» de Ajustes vuelve en las dos apps, con tres opciones: Claro, Oscuro, Sistema. Textos en `TextosDeAjustes`.
- Al arrancar, cada app aplica el tema guardado antes de mostrar la primera pantalla.

### Windows (`Firmath.App.WinUI`)

- `Temas/PapelNocturno.xaml` nuevo, con las mismas claves que `Papel.xaml` (tokens, pinceles y los recursos de Fluent redefinidos) y los valores de Papel nocturno del historial. `App.xaml` apunta `Dark` a él.
- Se quita `RequestedTheme="Light"` de `App.xaml`, para que `Default` siga al sistema.
- La implementación de la interfaz asigna `Raiz.RequestedTheme` de `MainWindow`: Claro → `Light`, Oscuro → `Dark`, Sistema → `Default`. Una asignación por cambio.
- Lo que no es XAML reacciona a `ActualThemeChanged` de la raíz, que es la única señal:
  - `PapelMicaBackdrop`: un solo controlador; cambia `TintColor`, `FallbackColor` y `SystemBackdropConfiguration.Theme` al esquema actual.
  - Barra de título: `AppWindow.TitleBar.PreferredTheme`.
  - `CapaDelSplash`: ya escucha `ActualThemeChanged`; su color sale del diccionario del esquema actual, no siempre de `Light`.
- En Windows 10 (sin Mica) el fondo es `{ThemeResource papel}`, que ya cambia solo.

### Android (`Firmath.App.Maui`)

- Dos paletas con las mismas claves: `Temas/Papel.xaml` y `Temas/PapelNocturno.xaml` (colores, `icono-relleno`, `icono-detalle` y `sombra-hoja`). Ninguna se fusiona en los recursos de la app: son los datos de la extensión.
- Extensión de marcado `Token` (`{t:Token tinta}`): devuelve un `AppThemeBinding` con el valor claro y el oscuro de esa clave. Sustituye a todos los `{DynamicResource <color>}` en las vistas y en `Estilos.xaml`.
- Para el código (`BarraDeSecciones` y similares): un método de ayuda que hace lo mismo sobre una propiedad enlazable (`SetAppTheme`/`SetAppThemeColor`), en lugar de `SetDynamicResource`.
- La implementación de la interfaz asigna `Application.Current.UserAppTheme`: Claro → `Light`, Oscuro → `Dark`, Sistema → `Unspecified`.
- Excepción que no puede enlazarse y reacciona a `Application.RequestedThemeChanged`:
  - `BarrasDelSistema`: color de la barra de estado, de la de navegación y del fondo de la ventana, y si sus iconos son claros u oscuros.
- Pantalla de inicio nativa: recursos `values-night` para que siga el modo del teléfono. Con el tema Claro u Oscuro fijado y el teléfono en el modo contrario, el splash sale en el modo del teléfono y la app en el suyo. *(Decisión mía: el splash nativo se pinta antes de que la app pueda leer los ajustes.)*

### Siempre claro, en los dos esquemas

La hoja del PDF, la vista previa de la firma y la apariencia que se estampa en el documento representan papel real: conservan sus colores claros fijos. Esto cubre el contraste de la vista previa en oscuro (#34). Lo mismo vale para lo que se dibuja encima de ese papel: en `HojaDeColocar`, el recuadro de colocación, las marcas de firmas existentes y sus etiquetas usan siempre los valores de la paleta clara, porque van sobre una hoja blanca; y el lienzo donde se dibuja la firma (`LienzoDeFirma`) es papel blanco con tinta oscura fija, igual que la vista previa y el estampado. Ninguno de los dos lienzos cambia con el tema. *(Decisión mía, a partir de que su fondo ya es blanco fijo.)*

Los colores escritos a mano que hoy cumplen ese papel (`CrearFirmaPage`, `ColocarPage`, `FirmadoPage`, `RenderizadorDeApariencia`) se revisan uno a uno: los que son «papel real» se quedan y se comentan; los que son interfaz pasan a token.

## Pruebas

- Unitarias (Presentation): el predeterminado es Sistema; lectura de los valores antiguos; guardar y leer cada tema; el ViewModel guarda y aplica al cambiar.
- Paridad de paletas: una prueba por plataforma que lee los dos archivos de paleta y falla si no tienen exactamente las mismas claves.
- Android, pronto: comprobar en el teléfono que `{t:Token}` funciona dentro de un `Style` y con XAML compilado antes de convertir todas las referencias. Si no funcionara, parar y volver al usuario.
- Aceptación en Windows con `winapp ui` (avisar antes: mueve el ratón y el teclado): 120 cambios con clics reales en Ajustes, relanzando entre tandas, y «Sistema» en vivo cambiando el modo de Windows.
- Aceptación en Android por adb: los tres temas, y «Sistema» en vivo cambiando el modo noche del teléfono.

## Orden y qué hacer si algo falla

Windows va primero, con su aceptación completa, antes de convertir las referencias de Android. *(Decisiones mías.)*

- Si `Default` no sigue en vivo el cambio de modo de Windows: se permite resolver el esquema a mano (`UISettings.ColorValuesChanged`) y asignar `Light` u `Dark` a la misma propiedad. Sigue siendo un solo interruptor.
- Si la app se cierra con clics reales: parar y volver al usuario con el volcado y el número de cambio. No hay receta conocida del cierre original más allá de `..\.wip-issue2\diagnostico-2.md`, y no se permite ninguno de los recursos de la lista de fracasos.

## Queda para quien lo construya

- Nombres concretos de la interfaz, de la extensión y de los archivos, siguiendo el repo.
- El control de la sección «Tema» en cada plataforma (radios, segmentos), siguiendo los estilos que ya existen.
- El orden de conversión de las vistas de Android.

## Después del código

ADR nuevo que sustituye al 0007, glosario, CHANGELOG, `docs/comprobacion-manual-fase-1.md`, manual (sección Ajustes), finales de línea CRLF, PR, revisión, y decidir qué pasa con #35.
