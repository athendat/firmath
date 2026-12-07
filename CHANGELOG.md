# Registro de cambios

Todos los cambios notables de FIRMATH se anotan aquí.

El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto usa [Versionado Semántico](https://semver.org/lang/es/). Las etiquetas de lanzamiento son `vX.Y.Z`.

## [Sin publicar]

## [1.0.3] - 2026-12-07

Versión de parche de la 1.0.2: fotografiar la firma en Android y su recorte (#104 y #105).

### Añadido

- Android: pantalla **Recortar**. Al fotografiar la firma o elegirla de la galería, la imagen se muestra derecha con un recuadro que se arrastra y se ajusta por las esquinas para encuadrar la firma. «Usar recorte» la lleva a Crear mi firma sin perder lo que ya estaba puesto; «Cancelar» o Atrás vuelven sin imagen (#105).

### Cambiado

- Windows y Android: una firma tomada de una imagen conserva sus colores reales; solo el papel claro pasa a transparente. Antes todo lo oscuro se pintaba de azul tinta (#105).

### Corregido

- Android: «Fotografiar mi firma» cerraba la app. Ahora abre la app de cámara del teléfono sin pedir permiso de cámara y, si algo falla, lo dice en la pantalla (#104).
- Android: en teléfonos con poca memoria, Android puede cerrar FIRMATH mientras la cámara está abierta. Al volver, la foto ya no se pierde: la app la recupera y abre Recortar con ella (#104).

## [1.0.2] - 2026-12-07

Versión de parche de la 1.0.1 con dos correcciones encontradas al preparar el expediente de registro (#100 y #101).

### Corregido

- Windows y Android: la fecha y hora de la apariencia de la firma (vista previa, Colocar, Confirmar y sello estampado en el PDF) es la hora del equipo. Antes salía la hora UTC sin decirlo: en Cuba, cuatro o cinco horas más tarde que la real. La hora firmada y la que muestra Verificar ya eran correctas (#100).

- Textos legales: los Términos y condiciones, la Política de privacidad y el Descargo de responsabilidad (versión 1.0) dicen que están en vigor desde el 7 de diciembre de 2026, como en firmath.cu. Antes, la página «Textos legales» del instalador de Windows mostraba el hueco «[FECHA DE PUBLICACIÓN DE FIRMATH 1.0]» (#101).

## [1.0.1] - 2026-12-06

Versión de parche de la 1.0.0 con cuatro correcciones encontradas al revisarla (#91 a #94).

### Corregido

- Windows: Crear firma ya no se corre a la derecha en Dibujar e Imagen ni salta al cambiar de pestaña o al empezar a dibujar. Usa el mismo margen que la Mesa (sin ancho máximo, el contenido centrado por los márgenes) y la vista previa tiene un alto fijo (#91).

- Windows y firma: un PDF cifrado con AES-256 por otra herramienta (como MuPDF) se ve en Colocar en lugar de en blanco, y se firma sin «No se pudo firmar». El visor dibuja una copia sin cifrar que solo existe en memoria, y la firma con iText vuelve a leer bien el nombre del campo que escribe (#92).

- Windows y Android: las tildes de la fuente Nothing You Could Do (Crear firma → Escribir) se ven separadas de la letra. Antes «María Pérez Díaz» se leía sin tildes; ahora el acento queda claro sobre la letra en la tarjeta del estilo y en la firma estampada en el PDF (#93).

- Windows: al importar un segundo certificado con «Recordar» marcado, la sesión sigue firmando con el predeterminado que ya había (si está vigente), como muestra Mis certificados y la tarjeta de la barra. Antes firmaba con el importado (#94).

## [1.0.0] - 2026-12-06

Primera versión estable de FIRMATH para Windows y Android. Reúne todo lo de las versiones candidatas 1.0.0-rc.1 y 1.0.0-rc.2, más los cambios de abajo, hechos tras la revisión pantalla a pantalla.

### Cambiado

- Android: con el teléfono en modo noche, la pantalla de inicio es azul tinta con la pluma y «Desarrollado por ATHENDAT» en blanco, como el icono de la app.

- Android: en Ajustes, el Tema se elige con un control segmentado (Claro, Oscuro, Sistema) cuyo indicador se desliza hasta la opción elegida, en lugar de tres botones de opción.

- Windows: Firmar, Verificar, Mis certificados y Ajustes ocupan todo el ancho junto a la barra lateral, con el margen del diseño, en lugar de una columna centrada; una línea separa la barra del contenido. Las cuatro comparten la misma cabecera, con el título a 34.

- Windows: en la barra lateral, el destino elegido va en tinta y negrita sobre azul lavado, sin la rayita de Fluent. La zona de arrastre de la Mesa lleva el icono del documento y recuerda que también se firma con clic derecho → Firmar con FIRMATH.

- Windows: Colocar y Confirmar son una sola pantalla. La franja de arriba, con el documento, los pasos «Abrir ✓ — Colocar — Firmar» y «Cancelar», se queda fija y solo cambia de estado, con una animación breve: Colocar se marca con un check, una línea en tinta recorre el separador y Firmar pasa a ser el paso actual. Debajo se desliza el paso. Con «Efectos de animación» desactivado en Windows, nada se mueve. Confirmar sigue el diseño: título «Revisa y firma» a 34 sin «Paso 3 de 3», y una tarjeta con sombra que reúne el resumen, el certificado, la contraseña y «Guardar como», con «Atrás» a la izquierda y «Firmar documento» a la derecha.

- Windows: Verificar sigue el diseño cuando el PDF no tiene firmas: «Este PDF no tiene firmas digitales» en Fraunces, el icono de la hoja con una raya y «Firmar este documento» subrayado. «Abrir otro PDF» es el botón secundario del diseño, con borde y texto en tinta.

- Windows: Verificar abierta desde la barra lateral ya no tiene el centro vacío: muestra la zona para arrastrar el PDF o pulsarla y elegirlo. La zona es ahora un solo componente, igual en Firmar, Verificar, Importar certificado y la imagen de Crear firma: recuadro discontinuo que se pone en tinta al pasar el ratón, título en Fraunces, y toda la zona se puede pulsar para elegir el archivo (antes, en Firmar e Importar solo el enlace).

- Windows: Mis certificados muestra las tarjetas en dos columnas, como en el diseño; las dos de cada fila miden lo mismo y ninguna se recorta, y en una ventana estrecha pasan a una sola columna. El titular va en Fraunces y «Usar por defecto» y «Quitar» van subrayados.

- Windows: Ajustes se centra en el área de contenido, en lugar de pegarse a la izquierda.

### Corregido

- Android: la pluma de la pantalla de inicio ya no sale dentro de un cuadrado (antes de Android 12) o un círculo (Android 12 o posterior) de color papel.

- Firmado ya no afirma que la firma es válida: el sello dice solo «FIRMADO», porque la validez la comprueba Verificar y depende de la autoridad del certificado (#31).

- Windows: al encoger la ventana, «Continuar» de Colocar ya no se aplasta (el panel se desplaza), las tarjetas de Mis certificados crecen con su contenido, las notas con icono parten la línea dentro de su tarjeta y las muestras de letra de Escribir reducen el nombre en lugar de cortarlo (#37).

## [1.0.0-rc.2] - 2026-12-05

### Corregido

- Windows 10: los títulos y la palabra FIRMATH vuelven a salir en Fraunces. La fuente se pide también por su nombre de familia, que es como la agrupa Windows 10; en Windows 11 no cambia nada (#80).

## [1.0.0-rc.1] - 2026-12-04

### Añadido

- La Mesa avisa cuando el certificado vence dentro de 30 días o menos: «Tu certificado vence el {fecha}. Renuévalo antes para seguir firmando.». Con varios certificados recordados, el aviso dice de quién es (#26).
- Mis certificados pide confirmación antes de quitar un certificado. La propia fila explica que, para volver a usarlo, habrá que importarlo de nuevo con su archivo .p12 o .pfx y su contraseña, y ofrece «Quitar» y «Cancelar». En Windows se opera con teclado (el foco va a «Cancelar» y Esc cierra la confirmación sin quitar nada); en Android, Atrás la cierra sin salir de la pantalla (#25).

### Cambiado

- Los textos de la app, el README, el glosario, los textos legales y el instalador afirman solo la compatibilidad comprobada: FIRMATH está comprobado con certificados de XETID. Softel, Tecnomática, Segurmática y DATYS están pendientes de comprobar (#22).
- El nombre de la autoridad del certificado se muestra como «Emitido por» en Importar y en la línea de cada firma de Verificar, como ya hacen Confirmar y Mis certificados; antes decía «Lo emitió» o «Certificado de». Verificar conserva «Autoridad de certificación» en los detalles técnicos (#27).
- Temas: **Sistema** reemplaza a «Como Windows» (Windows) y a «Del sistema» (Android). Sigue al modo claro u oscuro del sistema, también con la app abierta, y usa siempre los colores de FIRMATH (Papel o Papel nocturno), no el aspecto nativo. Una instalación nueva arranca en Sistema, en lugar de en Papel. En Windows, la barra de título, los menús y los diálogos del sistema también siguen al tema (#52, ADR 0008).
- La hoja del PDF, la vista previa de la firma y el lienzo donde se dibuja la firma son papel real y se ven siempre claros, también con Oscuro (#34, ADR 0008).
- Al actualizar, el tema guardado se conserva: «Claro» sigue en Claro y «Oscuro» sigue en Oscuro. «ComoWindows» (Windows), «DelSistema» (Android), un valor desconocido o un ajustes.json dañado pasan a Sistema (#52, ADR 0008).
- El sello de tiempo viene desactivado por defecto: una instalación nueva, un ajustes.json sin ese campo, dañado o ilegible firman sin contactar con ningún servicio de sellado. Quien ya lo activó conserva su elección (#75).

### Eliminado

- La comprobación de certificados revocados en línea (OCSP/CRL) sale de la 1.0: el ajuste «Comprobar certificados en línea» y el botón «Comprobar de nuevo» de cada firma desaparecen, y Verificar y Firmar ya no consultan la revocación en línea. Un ajuste guardado con esa opción activada no la reactiva (ADR 0006).

### Corregido

- Windows: «Ver firmas» desde Colocar ya no pierde la colocación. Verificar abierto así tiene la salida «Volver a Colocar», que vuelve con el mismo documento, página y recuadro. Esc, Alt+Izquierda y la tecla Atrás hacen lo mismo (#24).
- Cambiar de tema en Ajustes ya no cierra la app (#2, ADR 0008).
- Windows: el instalador incluye el runtime de .NET, así que la app ya no pide instalarlo para arrancar en un PC limpio. El MSIX se publica autocontenido en Release; el instalador pasa de 83,7 MB a 123,1 MB (el MSIX, de 76,9 MB a 120,1 MB). No se recorta (`PublishTrimmed=false`): WinUI, la reflexión de BouncyCastle y la serialización JSON hacen el recorte arriesgado en la 1.0 (#29).

## [0.2.1] - 2026-12-02

### Añadido

- Lanzamiento de Windows automático: al subir la etiqueta `vX.Y.Z`, un runner `windows-latest` de GitHub genera `FIRMATH-Setup-<versión>.exe` y lo adjunta al mismo GitHub Release que los APK de Android.
- Windows: FIRMATH aparece en «Abrir con» para certificados `.p12` y `.pfx`, y abre Importar con el archivo pidiendo solo la contraseña.

### Corregido

- Android: un archivo recibido que no se puede leer ahora se explica en la Mesa, con una salida para elegir el archivo a mano.
- Algunos certificados `.p12` y `.pfx` se trataban como un PDF al recibirlos desde fuera de la app; ahora abren Importar.
- Android: al abrir un certificado con FIRMATH, la contraseña queda enfocada y el teclado abierto.

## [0.2.0] - 2026-11-26

### Añadido

- Windows, rediseño de las pantallas (etapa 1, ADR 0004):
  - Barra lateral con Firmar, Verificar, Mis certificados y Ajustes, y al pie la tarjeta del certificado predeterminado (vigente, vence pronto, vencido o sin certificado). Se oculta durante la configuración inicial y el flujo de firma.
  - El splash va dentro de la ventana principal, sobre Mica, con «Desarrollado por ATHENDAT»: dura al menos 2 s y se funde en la app.
  - La ventana abre maximizada la primera vez y después recuerda su tamaño, su posición y en qué monitor estaba. Si ese monitor ya no existe, abre maximizada en el principal.
  - Tema «Como Windows», con los colores, el acento y Mica de Windows 11, elegido con un control segmentado en Ajustes.
  - Mesa y Ajustes según el diseño: línea de paso, enlace a Verificar y pie con la versión.
  - Los errores muestran título, frase y un botón de salida (volver a escribir la contraseña, elegir otro certificado, otro PDF u otra carpeta, comprobar de nuevo).
  - En la Bienvenida, «Desarrollado por Athendat», con el isotipo y un enlace a athendat.cu.
- Android, rediseño de las pantallas (etapa 2, ADR 0005):
  - Barra inferior con Firmar, Verificar, Certificados y Ajustes; en pantallas de 600 dp o más pasa a un riel lateral, y se oculta con el teclado abierto.
  - Mesa nueva: tarjeta del certificado (vigente, vence pronto o sin certificado), «Firmar un documento» con su paso y enlace a Verificar, «Abrir PDF» y los firmados hace poco.
  - Verificar se puede abrir desde la barra sin documento.
  - Colocar tiene botones para ir a la primera y a la última página.
  - «Abrir PDF», «Elegir mi certificado» y «Fotografiar mi firma» son tarjetas con acción que se tocan enteras.
  - Las barras del sistema y el fondo de la ventana toman el color del tema, sin el modo oscuro forzado de MIUI.
  - Crédito de ATHENDAT en el splash del sistema, y pie de Ajustes con la versión real.
- Instalador de Windows con la marca de FIRMATH (panel claro y oscuro, crédito de Athendat). Detecta la versión instalada: instala, actualiza conservando los datos, ofrece «Reparar» con la misma versión y nunca instala una anterior. Antes de tocar nada comprueba la arquitectura, la versión de Windows, las directivas, el espacio libre y si está la versión de desarrollo. Cada caso tiene su código de salida para instalaciones desatendidas.
- Licencia de código abierto: FIRMATH pasa a publicarse bajo la GNU AGPL-3.0-only (`LICENSE`), la misma que la de iText 9. Se añaden `NOTICE` (componentes de terceros), `TRADEMARKS.md` (uso del nombre y del logo), `SECURITY.md` (cómo informar de fallos) y `CLA.md` (borrador del acuerdo de contribución, pendiente de revisión legal). Los ensamblados llevan titular, copyright y licencia en sus metadatos.
- Cabecera SPDX (`AGPL-3.0-only`) y copyright de ATHENDAT S.R.L. en todos los archivos de código; `.editorconfig` la fija como plantilla para los nuevos.
- «Antes de empezar»: antes que cualquier otra pantalla, la app pide aceptar los Términos y condiciones, la Política de privacidad y el Descargo de responsabilidad (versión 1.0), con una casilla sin marcar. Guarda la versión aceptada y la fecha en `aceptacion.json`; una versión de la app con textos nuevos los vuelve a pedir. Sin aceptarlos no se llega a la Mesa (en Android, Atrás sale de la app), y un PDF de «Firmar con FIRMATH» espera a que se acepten. Los tres textos se abren en firmath.cu.
- Instalador de Windows: página «Textos legales» con los tres textos (`docs/legal`, convertidos a `textos-legales.rtf` con `generar-textos.py`); hay que aceptarlos para instalar. La aceptación queda anotada y la app ya no la vuelve a pedir; con `/SILENT` la pide la app.
- Textos legales: FIRMATH se usa por cuenta y riesgo del usuario y ATHENDAT no atiende reclamaciones (se quita reclamaciones@ y el plazo de respuesta); la Política de privacidad declara que firmath.cu carga la tipografía desde Google Fonts, que solo guarda estadísticas anónimas de descargas (Cloudflare, sin plazo) y que los correos se conservan 5 años.
- Ajustes › Acerca de: la licencia AGPL-3.0 y enlaces al código fuente, a la licencia, a los componentes de terceros y a los textos legales.

### Cambiado

- Android: la copia de seguridad del sistema ya no incluye la apariencia de la firma (`apariencia.json`) ni los recientes (`recientes.json`), además de los certificados. Solo se copian los ajustes y la colocación.
- Windows: el editor que muestra el paquete MSIX pasa a ser «ATHENDAT S.R.L.».
- Windows: «Del sistema» pasa a llamarse «Como Windows». Quien lo tenía elegido sigue en él. El tema por defecto de una instalación nueva es Papel. En Android se sigue llamando «Del sistema».
- Windows: desaparecen los enlaces «Volver a la Mesa» de Ajustes, Verificar y Mis certificados. Se navega con la barra lateral.

- El motor PDF por defecto de las apps pasa de miPDFlib a iText 9.8: Adobe Acrobat mostraba «Expected a dict object» al verificar los PDF firmados con miPDFlib. miPDFlib sigue en la solución como alternativa (ADR 0001).
- Windows: la carpeta por defecto de los firmados pasa de `Documentos\Firmados` a `C:\Users\<usuario>\FIRMATH\Firmados`, fuera de las carpetas que el Acceso controlado a carpetas de Defender bloquea y fuera de `%APPDATA%`, que MSIX redirige a una copia privada del paquete que las demás apps no ven. Un ajuste guardado con una carpeta antigua por defecto (`Documentos\Firmados` o `%APPDATA%\FIRMATH\Firmados`) se migra; una carpeta elegida por el usuario se conserva, y los firmados ya hechos no se mueven.
- Android: Colocar y Confirmar ya no tienen «Cancelar», y Verificar, Mis certificados y Ajustes no tienen botón Atrás: se navega con la barra.
- Confirmar y Mis certificados muestran «Emitido por» con el nombre de la autoridad de certificación; Verificar la llama «Autoridad de certificación».

### Corregido

- Android: la firma visible ya no deja un «PDF dañado» (iText no cargaba sus registros por defecto en Android).
- Un PDF reparado sin firmas previas (por ejemplo, impreso desde Chrome con una entrada xref rota) se firma reescribiéndolo entero en lugar de rechazarse como dañado (ADR 0003).
- Colocar dibuja la apariencia con el código actual: una firma guardada con una versión anterior ya no muestra «Firmado digitalmente» sin el resto.
- Android: tocar «Verificar» sin documento ya no cierra la app.
- Android: el selector de tema y los interruptores de Ajustes se repintan bien al cambiar de tema.

## [0.1.0] - 2026-11-19

Primera versión: la fase 1 completa (Windows y Android). Quedan pendientes las comprobaciones manuales de `docs/comprobacion-manual-fase-1.md`.

### Añadido

- Firmar un PDF en tres pasos (abrir, colocar y firmar) con un certificado .p12 o .pfx de las autoridades cubanas, sin conexión y sin que el documento salga del equipo. El original nunca se modifica.
- Apariencia de la firma dibujada con el dedo, el ratón o el lápiz, escrita con tres estilos de letra manuscrita o tomada de una imagen, con nombre, fecha y hora, lugar, motivo y logo opcionales; también firma invisible.
- Firmas PAdES incrementales: una segunda firma conserva la primera. El hash se elige según la clave del certificado y se rechazan los certificados que no permiten firmar documentos, los PDF con DocMDP P=1 y los PDF reparados al abrirlos.
- Sello de tiempo RFC 3161 y comprobación de revocación (OCSP/CRL) opcionales.
- Verificar firmas de un PDF recibido, con cuatro estados en español llano (Válida, No comprobada, Documento modificado, No válida) y los detalles técnicos en una sección plegable.
- Confianza solo en las autoridades cubanas incluidas (Softel, Tecnomática, Segurmática, XETID y DATYS), igual en Windows y en Android y sin usar el almacén del sistema (ADR 0002).
- Mis certificados: certificados recordados y cifrados en el equipo (DPAPI en Windows, Android Keystore en el móvil). La contraseña nunca se guarda.
- Windows (WinUI 3): arrastrar y soltar, menú «Firmar con FIRMATH» del Explorador, instancia única, Mica en Windows 11 y temas claro y oscuro.
- Android (.NET MAUI): abrir un PDF o un certificado desde otras apps con Compartir, y distribución por APK.
- Ajustes: guardado al instante, recordar la colocación, comprobación en línea, sello de tiempo y versión de la aplicación.
- Motor PDF intercambiable con las reglas del producto en Core: miPDFlib (el que se usa) e iText (respaldo), con una batería de contrato común (ADR 0001 y 0003).
- Versión única del producto en `Directory.Build.props`, de la que salen la versión de Android (versionName y versionCode) y la del paquete MSIX.
- Esqueleto de la app WPF (fase 2).
- Integración continua (compila y prueba en Linux) y lanzamiento de Android: al subir la etiqueta `v0.1.0` se publica dos APK firmados (arm64-v8a y armeabi-v7a) y sus sumas SHA-256 en un GitHub Release.

[Sin publicar]: https://github.com/athendat/firmath/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/athendat/firmath/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/athendat/firmath/compare/v1.0.0-rc.2...v1.0.0
[1.0.0-rc.2]: https://github.com/athendat/firmath/compare/v1.0.0-rc.1...v1.0.0-rc.2
[1.0.0-rc.1]: https://github.com/athendat/firmath/compare/v0.2.1...v1.0.0-rc.1
[0.2.1]: https://github.com/athendat/firmath/compare/v0.2.0...v0.2.1
[0.2.0]: https://github.com/athendat/firmath/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/athendat/firmath/releases/tag/v0.1.0
