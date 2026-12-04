# Tres temas: Claro, Oscuro y Sistema

Sustituye al [ADR 0007](0007-sin-modo-oscuro-en-1-0.md). Fecha: 2026-12-03 (#52, cierra #2 y cubre #34, revierte #35).

## Contexto

El ADR 0007 quitó el modo oscuro de la 1.0 por tres motivos: cambiar de tema en Ajustes cerraba la app (#2), la vista previa de la firma apenas se veía en oscuro (#34) y el diseño inicial solo definía el tema claro. Desde entonces la 1.0 tiene un único tema, Papel, y quien usa Windows o el teléfono en oscuro no puede cambiarlo.

Los tres motivos tienen ahora respuesta:

- El cierre (#2) venía del sistema de temas anterior, que repintaba la app recargando diccionarios. La prueba desechable del 2026-12-03 cambió el tema 120 veces con una sola asignación del interruptor, sin cerrar la app.
- La vista previa de la firma (#34) se resuelve tratando el papel como papel real: la hoja del PDF, la vista previa de la firma, el lienzo donde se dibuja y la apariencia estampada se ven siempre claros, en los dos temas.
- El diseño oscuro se toma de la paleta Papel nocturno del historial, con las mismas claves que Papel.

## Decisión

FIRMATH ofrece tres temas, con el mismo nombre y el mismo significado en Windows y en Android, en la sección «Tema» de Ajustes:

- **Claro**: la paleta Papel.
- **Oscuro**: la paleta Papel nocturno.
- **Sistema**: Papel o Papel nocturno, según el esquema claro u oscuro del sistema. Cambia sola cuando el sistema cambia, también con la app abierta.

El predeterminado es Sistema. Cambiar de tema se aplica al momento y nunca cierra la app.

### Principio

Igual que en la web con `prefers-color-scheme` y variables CSS:

- Cada token de color se define **una vez por esquema**, con las mismas claves en Papel y en Papel nocturno.
- La app solo decide **qué esquema está activo**, con **un solo interruptor** por plataforma. Cambiar de tema cambia esa propiedad y nada más.
- «Sistema» sigue al sistema con el mecanismo nativo de cada plataforma, sin código propio que lo vigile.

Implementación:

- **Windows**: `ThemeDictionaries` de la app con `Light` → `Papel.xaml` y `Dark` → `PapelNocturno.xaml`. El interruptor es `RequestedTheme` del elemento raíz de la ventana: `Light`, `Dark` o `Default` (Sistema).
- **Android**: `Temas/Papel.xaml` y `Temas/PapelNocturno.xaml` con las mismas claves, que no se fusionan en los recursos de la app. La extensión de marcado `{t:Token clave}` devuelve un `AppThemeBinding` con los dos valores. El interruptor es `Application.UserAppTheme`: `Light`, `Dark` o `Unspecified` (Sistema).

Lo que no puede enlazarse con un token reacciona por código, y solo en estos casos:

- En Windows, el Mica teñido, el tema de la barra de título y el color del texto del splash leen el esquema actual de la raíz al cambiar su `ActualThemeChanged`.
- En Android, las barras del sistema (estado, navegación y fondo de la ventana) reaccionan a `Application.RequestedThemeChanged` en `BarrasDelSistema`. Es la única pieza de Android que reacciona por código al cambio de tema.

La pantalla de inicio nativa de Android tiene recursos `values-night` y sigue el modo del teléfono, no el tema elegido, porque se pinta antes de que la app pueda leer los ajustes.

### Papel real, siempre claro

La hoja del PDF, la vista previa de la firma, la apariencia estampada y el lienzo donde se dibuja la firma son papel real. Conservan colores claros fijos en los dos temas. Lo que va encima de esa hoja (el recuadro de colocación, las marcas de firmas existentes y sus etiquetas) usa siempre la paleta clara, porque va sobre papel blanco.

Los colores escritos a mano en las vistas se revisan uno a uno: los que son papel real se quedan y llevan un comentario que lo dice; los que son interfaz pasan a token.

### Qué queda prohibido

Lo que provocó #2 o descarta el diseño:

- Recuperar la arquitectura de temas anterior a #35: `ServicioDeTema`, `PaletaDelTema`, `AcentoDeTinta.xaml` y `Refrescar()`.
- Sustituir, añadir o quitar diccionarios de recursos con la app abierta.
- Forzar el repintado pasando por el tema contrario, recargando páginas o reemplazando `XamlControlsResources`.
- Colores que dependan de código que alguien tenga que acordarse de llamar al cambiar de tema, salvo las excepciones de arriba (lienzos y elementos nativos).
- Resolver un color con código por vista (`RequestedTheme` o `SetDynamicResource` repartidos por las pantallas) cuando un token o un `AppThemeBinding` basta.
- Un tema «Sistema» que adopte el aspecto nativo de la plataforma: sin color de acento del usuario, sin Mica sin tinte y sin Material You. Los colores de «Sistema» son siempre los de FIRMATH.
- Repintar la ventana de Windows o las barras de Android a mano desde las vistas.

Fuera de alcance: rediseñar la paleta oscura (se usan los valores de Papel nocturno que ya existieron) y la app WPF.

### Lo que hace el ajuste guardado

- Un ajuste `"Claro"` o `"Oscuro"` se respeta.
- `"Sistema"`, la falta de la clave, un valor desconocido o un archivo de ajustes dañado se leen como Sistema.
- Los valores de versiones anteriores, `"ComoWindows"` y `"DelSistema"`, se leen como Sistema. Quien los tenía elegido pasa a Sistema al actualizar.

## Consequences

- El ADR 0007 queda sustituido. Su texto se conserva como registro histórico.
- Ajustes ofrece «Claro», «Oscuro» y «Sistema» en las dos plataformas. «Como Windows» y «Del sistema» desaparecen del glosario y de la interfaz.
- Una instalación nueva arranca en Sistema. Antes, en Windows arrancaba en Papel.
- Windows ya no fija `RequestedTheme="Light"` en la aplicación: la barra de título, los menús y los diálogos del sistema también siguen al tema elegido.
- La pantalla de inicio de Android sigue el modo del teléfono, no el tema elegido.
- Cada color nuevo se define en Papel y en Papel nocturno a la vez. Una prueba de paridad falla si una de las dos paletas tiene una clave que la otra no tiene.
- La parte del ADR 0005 que pedía el icono relleno en papel para el tema oscuro vuelve a aplicarse.
- Los colores en pantalla (el interruptor, el Mica, las barras del sistema y la resolución de tokens) no tienen prueba unitaria: se comprueban a mano con `docs/comprobacion-manual-fase-1.md`.
