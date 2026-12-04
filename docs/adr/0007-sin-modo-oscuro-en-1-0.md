# Sin modo oscuro en la 1.0

> **Estado: sustituido por el [ADR 0008](0008-tres-temas-claro-oscuro-y-sistema.md)** (2026-12-03, #59). La 1.0 vuelve a tener modo oscuro, con tres temas: Claro, Oscuro y Sistema. Este texto se conserva como registro de la decisión anterior.

La 1.0 de FIRMATH no tiene modo oscuro, ni en Windows ni en Android. Quedan dos temas, los dos claros: «Claro» (la paleta Papel) y, en Windows, «Como Windows», que usa el estilo Fluent de Windows siempre en su variante clara, aunque el sistema esté en modo oscuro. En Android, la opción equivalente se llama «Del sistema» y también muestra Papel siempre. Lo decidimos el 2026-12-02 por tres motivos: el cierre de la app al cambiar de tema (#2), el contraste de la vista previa en oscuro (#34) y que el diseño inicial solo define el tema claro.

Los diccionarios oscuros se han borrado del repositorio: `Papel nocturno` (`PapelNocturno.xaml` en Windows y en Android) y la variante oscura de Como Windows (`ComoWindowsOscuro.xaml`). Se recuperan desde git: el commit `b864fa4` de `origin/main`, sobre el que se basa esta rama, todavía los contiene. Esta decisión sustituye la parte del ADR 0005 que pide el icono relleno en papel para el tema oscuro (ver la nota al final de ADR 0005). El modo oscuro podrá volver en una versión posterior, con su propio diseño y no como una copia de la paleta de papel.

Un ajuste guardado con `"Tema": "Oscuro"` de una versión anterior se lee como Claro y desaparece al guardar.

## Consequences

- Ajustes ofrece solo «Claro» y «Como Windows» en Windows, y «Claro» y «Del sistema» en Android. El enum `Tema` no tiene el valor `Oscuro`.
- La app fija `RequestedTheme="Light"` en Windows, así que la barra de título, los menús y los diálogos del sistema también se ven claros, y «Como Windows» no cambia con el modo de Windows. En Android, la app fija `UserAppTheme` en claro y la pantalla de inicio es la de Papel también con el teléfono en modo noche.
- Un ajuste de «Como Windows» no cambia el aspecto de la app cuando Windows pasa a oscuro, ni al arrancar ni con la app abierta.
- Volver al modo oscuro exige diseñar la paleta oscura, revisar el contraste de la vista previa y de la firma, y cambiar el registro de los dos temas en Ajustes.
