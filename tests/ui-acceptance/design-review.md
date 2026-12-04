# Revisión de la app de Windows contra el diseño inicial

Fecha: 2 de diciembre de 2026. Tema claro (paleta Papel).

**Fuentes.** El diseño son los 11 artboards de «FIRMATH — Pantallas» (1280 × 800) y `ds/firmath/tokens.json`. La app se revisa en las capturas de `out/ui-acceptance/`. Abreviaturas de rutas, relativas a la raíz del repo:

| Alias | Carpeta | Tamaño |
|---|---|---|
| `A/` | `out/ui-acceptance/design-review/20261202-1408-windows/screens/` | 1280 × 800 lógicos (1600 × 1000 px al 125 %) |
| `B/` | `out/ui-acceptance/design-review/20261202-1409-windows/screens/` | 1280 × 800 |
| `M/` | `out/ui-acceptance/design-review-max/20261202-1411-windows/screens/` | maximizada (1938 × 1038 px de captura, unos 1535 × 822 lógicos de cliente) |
| `S/` | `out/ui-acceptance/design-review-1024x640/20261202-1412-windows/screens/` | 1024 × 640 |

**Cómo se mide.** Las cifras en «px lógicos» salen de dividir los píxeles de la captura entre 1,25. El área de cliente empieza en x = 9 px de la captura, porque el borde invisible de la ventana ocupa unos 9 px. La barra lateral termina hacia x = 299 px. Los colores se muestrearon con PIL sobre las capturas. Cuando un valor no se puede medir con fiabilidad, se dice.

**Notas sobre las capturas** (no son fallos de la app):
- `A/03-crear-firma-dibujar.png` es idéntica a `A/03-crear-firma-imagen.png`: muestra la pestaña Imagen. **No hay captura de la pestaña Dibujar**, así que el lienzo no se revisa.
- `A/05a-colocar-sin-firma.png` y `A/05b-colocar-con-firma.png` son iguales, porque la colocación recordada ya pone la firma. **No hay captura del estado «Haz clic aquí»**, ni del botón Continuar deshabilitado.
- En `A/` y `M/` la vista previa de la firma muestra una imagen de firma de una sesión anterior, no la del certificado de prueba.
- Faltan capturas de los estados «Firmando…» de Confirmar, «Este PDF no tiene firmas digitales» de Verificar, Verificar con firma válida o con documento modificado, y un certificado que vence pronto o ya vencido.

---

## 1. Resumen

### Fidelidad por pantalla

| Pantalla | Fidelidad | En una línea |
|---|---|---|
| Aceptación (00) | — | No está en el diseño. Sigue el estilo Papel, pero el botón deshabilitado no usa los colores del diseño. |
| Bienvenida | **media** | Estructura e ilustración fieles. Cambian el antetítulo, el pie, los iconos y el peso del título. |
| Importar certificado | **media** | Textos fieles. La contraseña ya no va en una sola tarjeta, y el título de «listo», los datos, los botones y la zona de soltar se apartan del diseño. |
| Crear firma | **media** | La rejilla 1,35 : 1 se respeta. Falta el antetítulo, cambian las opciones por defecto, faltan pistas y las muestras de letra salen truncadas. |
| Mesa | **media** | Los bloques son los del diseño, pero la zona de soltar no tiene icono ni título en Fraunces y **el panel está descentrado**. |
| Colocar | **alta** | Es la pantalla más fiel. A 1024 × 640 el botón Continuar desaparece. |
| Confirmar | **baja** | Falta la barra de pasos con Cancelar, el contenido se reparte en bloques sueltos y toda la frase va en negrita. |
| Firmado | **baja** | Pasa de dos columnas a una centrada, el sello es rectangular, los botones no llevan iconos y el título es más pequeño. |
| Verificar | **media-alta** con documento | La tarjeta de firma y los detalles técnicos son fieles. El estado vacío lo cubre #30. |
| Mis certificados | **media** | La tarjeta de la derecha se recorta, los nombres no van en Fraunces y «Vigente» no va en verde. |
| Ajustes | **media** | El panel va centrado y no alineado a la izquierda, el control de tema cambia de sitio y de color, y hay filas añadidas o que faltan. |
| Estados (errores) | **media** | Se respeta el patrón «palabra + frase + salida», pero con el InfoBar rosa de Fluent en lugar de la tarjeta blanca con borde lacre. |

### Los 5 problemas más visibles

1. **El panel central de la Mesa está descentrado.** A 1280 deja 203 px lógicos a la izquierda y 14 a la derecha; maximizada, 338 y 150. Cada pantalla de primer nivel usa además un ancho y una alineación distintos.
2. **A 1024 × 640, Continuar desaparece en Colocar.** El botón queda reducido a una línea de 2 px sobre «Atrás» y no se puede avanzar con el ratón (`S/05-colocar.png`).
3. **Contenido recortado.** En Mis certificados, la tarjeta del certificado predeterminado pierde «Quitar» y la «g» de «Vigente» (`A/09`, `M/09`). En Crear firma a 1024, la nota informativa corta «con tu» (`S/03`). Las muestras de letra se cortan con «…» (`A/03-escribir`).
4. **Los controles son los de Fluent, no los del sistema Papel.** Los botones miden 32 px de alto con texto normal (diseño: 40–44 px y peso 600), los campos 32 px (diseño: 40–44), «Atrás» es un botón secundario a la derecha en lugar de un enlace a la izquierda, y el botón deshabilitado es gris `#C0C1BD` con texto blanco (diseño: `#E4DED2` con texto `#6B6B72`).
5. **Confirmar y Firmado pierden la estructura del diseño.** Confirmar no tiene barra de pasos ni Cancelar. Firmado no tiene las dos columnas, el sello circular ni los iconos de los botones. Las zonas de soltar de la Mesa e Importar no tienen icono ni título en Fraunces, y el «o» de «o elige…» sale pegado y descolgado.

---

## 2. Revisión por artboard

Columnas: **diseño** (valor del HTML o de los tokens) · **app** (lo que se ve) · **categoría** (`fallo`, `desviación aceptada` con su motivo, o `mejora`) · **issue**.

### 2.0 Elementos comunes a todas las pantallas

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Barra de título | 36 px, «FIRMATH» en Fraunces 15/600 con espaciado 0,06em en `tinta`, borde inferior `pliegue` | Unos 49 px lógicos (línea en y = 61 px), «FIRMATH» en Fraunces con espaciado, tinta, borde inferior | desviación aceptada: altura de la barra de título nativa de Windows 11 | — |
| Título de pantalla (h1) | Fraunces **400**, 34 px, `#121A45` (el token `titulo` dice 28/500) | Fraunces de trazo claramente más grueso, parece 600. La «I» de «Importa» mide 35 px de captura (28 lógicos), que corresponde a un cuerpo de unos 40 px, no 34. Es una estimación: depende de la altura de mayúscula de Fraunces | fallo (peso). Tamaño por confirmar en el XAML | nuevo |
| Fondo | `papel` `#F8F5EE` liso | `#F8F5EF` con vetas diagonales claras (Mica o grano) en la mitad derecha | desviación aceptada: el token admite grano del 2–3 %. Conviene comprobar que no quede bajo texto | — |
| Botón primario | 40 px (44 en Bienvenida, Confirmar y Firmado), radio 6, `tinta`, texto `#FFFFFF` 14–15/**600** | `#1E2C6E` correcto, **32 px** de alto (40 px de captura), texto de peso normal | fallo | nuevo |
| Botón deshabilitado | fondo `#E4DED2`, texto `#6B6B72` | fondo `#C0C1BD`, texto blanco: contraste muy bajo | fallo | nuevo |
| «Atrás» | enlace `tinta` a la izquierda del pie, con el primario a la derecha | botón secundario blanco con borde, a la derecha junto al primario (Importar, Crear firma, Confirmar) | fallo | nuevo |
| Enlaces | `tinta` `#1E2C6E`, subrayados (estilo por defecto de `a`) | `#121A45` (tinta-profunda), sin subrayar (HyperlinkButton) | fallo menor | nuevo |
| Campos de texto | 40 px (44 en Contraseña de Confirmar), borde 1 px `grafito-suave` `#6B6B72`, radio 6 | TextBox de Fluent de **32 px**, borde claro con línea inferior de acento. El token avisa de que `pliegue` no basta para controles | fallo | nuevo |
| Navegación lateral | 232 px, borde derecho `pliegue`, elemento activo con fondo `tinta-lavada` `#DDE2F2`, texto `tinta` 600 | Ancho correcto. **No se ve el borde derecho.** El activo tiene fondo `#F0ECE5`, texto `#191918` normal y una píldora azul a la izquierda (NavigationView) | fallo (estado activo); estructura aceptada por el ADR 0004 | nuevo |
| Iconos de la barra | Firmar: hoja con garabato; Mis certificados: tarjeta con círculo | Hoja lisa; tarjeta con roseta | fallo menor | nuevo |
| Tarjeta del certificado al pie | Solo en la Mesa: nombre 13/600, «✓ Vigente hasta mar. 2028» con el check en línea | En todas las pantallas de primer nivel. Check grande a la izquierda centrado en vertical y nombre en dos líneas | desviación aceptada: el ADR 0004 pone la tarjeta al pie de la barra | — |
| Errores en pantalla | Estados: tarjeta blanca, borde 1 px `lacre`, palabra en `lacre`, botón secundario | InfoBar de Fluent con fondo `#FDE7E9`, icono rojo relleno, título en negro `#1B1819` | fallo (colores fuera de los tokens) | nuevo |
| Nombres accesibles | — | — | ya cubierto | #33 |

### 2.1 Main (Bienvenida) — `B/01-bienvenida.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Estructura | Rejilla de 2 columnas, margen lateral de 96 px, separación de 64 px. Texto a la izquierda, hoja girada −1,5° a la derecha. Pie de 48 px | Igual: 2 columnas con la hoja girada. La columna de texto empieza en x = 195 lógicos, no en 96, y el bloque queda centrado | desviación tolerable | — |
| Antetítulo | «BIENVENIDA»: 13 px, **mayúsculas**, espaciado 0,08em, `#6B6B72` | «Bienvenida» con espaciado pero **sin mayúsculas** | fallo | nuevo |
| Título | «Tu firma, con validez legal, en tres pasos.» Fraunces 400, 52 px, interlínea 1,08, `#121A45` | Mismo texto, en dos líneas. La «T» mide 34 px lógicos de alto, compatible con 52 px. **Peso visiblemente mayor que 400** | fallo (peso) | nuevo |
| Párrafo | 17 px, interlínea 1,55, ancho máximo 460, alineado con el título | Mismo texto, pero **sangrado unos 5 px lógicos** respecto al título (x = 250 frente a 244 px) | fallo | nuevo |
| Tarjeta «Qué necesitas» | `papel-hoja`, borde `pliegue`, radio 8, relleno 20/24. Iconos: tarjeta de certificado y llave-flecha | Igual de forma. **Los dos iconos son la misma llave** | fallo menor | nuevo |
| Textos de la tarjeta | «Tu certificado digital, en un archivo .p12 o .pfx» · «La contraseña de ese certificado. No la guardamos.» | Idénticos | ok | — |
| Botón «Empezar» | 44 px, relleno 24, 15/600 | 44 px de alto (55 px de captura), correcto; texto de peso normal | fallo (peso) | nuevo |
| «Unos 2 minutos, solo la primera vez» | 13 px, `#6B6B72` | Idéntico | ok | — |
| Ilustración | Hoja de 420 × 540, título en una línea (Fraunces 18), 7 líneas, firma, «Por el prestador», sello circular de 84 px abajo a la derecha, aparte de la firma | Título partido en 2 líneas. El sello se monta sobre el final del trazo de la firma | fallo menor | nuevo |
| Pie izquierdo | «Nada sale de tu PC. Funciona sin conexión.» 13 px, margen de 96 | Mismo texto, con un margen de unos 49 lógicos | fallo menor (alineación) | nuevo |
| Pie derecho | «**FIRMATH** de ATHENDAT», con FIRMATH en Fraunces `tinta` | «[logo] Desarrollado por **Athendat**», con Athendat en violeta `#3A0CA3`, un color que no está en la paleta | fallo (texto y color) | nuevo |

### 2.1b Aceptación (no está en el diseño) — `B/00-aceptacion.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Pantalla entera | No existe | Antetítulo FIRMATH, título «Antes de empezar», tarjeta con 3 enlaces, casilla y botón | mejora (requisito legal) | — |
| Botón deshabilitado «Aceptar y continuar» | (patrón de deshabilitado: `#E4DED2` con texto `#6B6B72`) | Gris con texto blanco, poco contraste | fallo (el mismo de 2.0) | nuevo |

### 2.2 Certificado (Importar) — `B/02-importar-vacio.png`, `A/02-importar-contrasena.png`, `A/02-importar-error.png`, `A/02-importar-listo.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Columna | 640 px, centrada | **576 px**, desplazada unos 16 px lógicos a la derecha del centro (a los tres tamaños) | fallo | nuevo |
| Antetítulo y título | «Configuración inicial · 1 de 2» / «Importa tu certificado» | Idénticos. Peso del título: ver 2.0 | ok | (#32 para el caso con la app ya configurada) |
| Entradilla | «…Softel, Tecnomática, Segurmática, XETID o DATYS.» | Idéntica. El diseño también nombra las cinco | ya cubierto | #22 |
| Zona de soltar (vacío) | 640 × 260, borde de trazos 1,5 px `#6B6B72`, fondo `papel-hoja`, **icono de tarjeta de 40 px** | 576 × 199 px lógicos, **sin icono**, fondo igual al de la página (transparente) | fallo | nuevo |
| Texto de la zona | «Arrastra aquí tu certificado» 16/600 · «o elige el archivo · .p12 o .pfx» | Textos iguales, pero el «**o**» sale pegado a «elige» («oelige»), más pequeño y descolgado, y «· .p12 o .pfx» queda más alto que el enlace | fallo | nuevo |
| Estado contraseña: estructura | **Una tarjeta** `papel-hoja` con sombra que reúne icono de documento, nombre de archivo, «Elegir otro», campo, ayuda y «Abrir certificado» a la derecha | Tarjeta con borde y sin sombra que solo lleva archivo y «Elegir otro», **sin icono**. El campo, la ayuda y el botón quedan fuera, con el botón alineado a la izquierda | fallo | nuevo |
| Etiqueta del campo | «Contraseña del certificado», 14/600 | Mismo texto, peso normal | fallo menor | nuevo |
| Campo | 40 px | 32 px | fallo | nuevo |
| Ayuda | «La contraseña de tu certificado. No la guardamos.», 6 px bajo el campo | Mismo texto, pero a unos 33 px lógicos del campo (queda un hueco reservado) | fallo | nuevo |
| «Abrir certificado» | Siempre habilitado: valida al pulsar | Deshabilitado y gris mientras el campo está vacío | desviación aceptable, pero con el estilo de deshabilitado incorrecto (2.0) | nuevo |
| Error | Borde del campo en `lacre`, línea `lacre` con icono: «Esa contraseña no abre el certificado. Prueba otra vez.» | InfoBar rosa con título «Contraseña incorrecta», el mismo texto y el botón «Volver a escribirla» (es el patrón de Estados). El borde del campo **no cambia a lacre** | fallo (color); patrón aceptable | nuevo |
| Listo: encabezado | «Certificado listo», 14/600, en `sello-valido` `#2E6B4F`, con icono de check en círculo | Unos 20 px semibold en **grafito** `#2A2A2E`; check verde sin círculo | fallo | nuevo |
| Listo: datos | Rejilla de 2 × 2 con la etiqueta (12 px) encima del valor. Titular en **Fraunces 20 `#121A45`**, el resto en 15 px | Tabla de etiqueta y valor en dos columnas. Titular en Segoe negrita | fallo | nuevo |
| Etiqueta «Lo emitió» | «Lo emitió» | Igual (el nombre del emisor cambia de una pantalla a otra) | ya cubierto | #27 |
| Casilla «Recordar…» | Separador `pliegue` encima. Texto «Recordar este certificado en este equipo» + nota de 13 px | Textos idénticos, **sin separador** | fallo menor | nuevo |
| Tarjeta de listo | Sombra `sombra-hoja`, sin borde | Borde de 1 px, sin sombra apreciable | fallo menor | nuevo |
| Pie | «Atrás» (enlace) a la izquierda, al fondo de la ventana. «Continuar» a la derecha | Los dos botones a la derecha, justo debajo del contenido | fallo (2.0) | nuevo |

### 2.3 CrearFirma — `A/03-crear-firma-escribir.png`, `A/03-crear-firma-imagen.png` (la pestaña Dibujar no se capturó)

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Antetítulo | «Configuración inicial · 2 de 2» | **Falta** | fallo | nuevo |
| Título y entradilla | «Crea tu firma» / «Así se verá en la página. La validez la pone tu certificado al firmar.» | Idénticos | ok | — |
| Rejilla | 1,35fr / 1fr, separación de 32, márgenes de 64 | Proporción 1,35 y separación de 32 correctas. Márgenes 90/60 lógicos en Escribir y **122/28 en Imagen**: el contenido salta unos 32 px lógicos al cambiar de pestaña | fallo | nuevo |
| Pestañas | 40 px, subrayado de 2 px `tinta`, la activa en 600 | Equivalentes | ok | — |
| Escribir: campo «Tu nombre» | Etiqueta 14/600, campo de 40 px | Etiqueta de peso normal, campo de 32 px | fallo | nuevo |
| Escribir: muestras | 3 botones de 112 px, borde de 2 px `tinta` en la elegida, muestra «María Pérez» | Alto de unos 111 px y borde correctos. El nombre completo sale **truncado con «…»** («Ana Pérez (ce…») | fallo | nuevo |
| Imagen | Zona de 180 px con icono, «Arrastra una foto o escaneo de tu firma», «PNG o JPG · mejor sobre papel blanco» y nota con icono de info | Idéntico, unos 179 px | ok | — |
| Vista previa | Tarjeta con sombra y relleno 20. Recuadro de trazos `#DDE2F2` de 92 px como mínimo con el **trazo a la izquierda y, a la derecha y tras una línea `pliegue`, el texto**: «Firmado digitalmente / por… / fecha / lugar» | Recuadro de unos 166 px de alto con solo la firma, **sin el bloque de texto**. Con todas las casillas desmarcadas no se puede ver si el bloque aparece al marcarlas | fallo (falta «Firmado digitalmente»; el diseño lo muestra siempre) | nuevo |
| «Acompaña tu firma con»: valores por defecto | Nombre ✓, Fecha y hora ✓, Lugar ✓; Motivo y Logo sin marcar | **Las cinco desmarcadas** | fallo | nuevo |
| Pistas de las opciones | Nombre: nombre · «Del reloj del equipo» · «Ej.: Conforme» · «La Habana» · «Imagen PNG» | Faltan las de **Motivo** y **Lugar** | fallo | nuevo |
| Pie | «Atrás» (enlace) a la izquierda, «Guardar firma» a la derecha | Los dos botones a la derecha | fallo (2.0) | nuevo |
| Esc no cierra Crear firma | — | Ya observado en la exploración | ya conocido | — |

### 2.4 Mesa — `B/01b-tras-atras.png` (vacía), `A/04-mesa.png`, `A/04b-mesa-con-recientes.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Márgenes del panel | Relleno de 40/56: el contenido ocupa el ancho entero menos 56 px a cada lado (936 px) | Contenido de **815 px**, con **203 px lógicos a la izquierda y 14 a la derecha** (x de 553 a 1572 px) | fallo | nuevo |
| Título | «Firmar un documento» · «Paso 1 de 3 · Abre el PDF», este en 15 px `#6B6B72` | Textos idénticos. El subtítulo sale en **grafito `#2A2A2E`** | fallo menor | nuevo |
| Enlace a Verificar | «¿Recibiste un PDF firmado? Verifícalo» con icono de check en círculo, alineado a la derecha del panel | Mismo texto, con check sin círculo; acaba unos 15 px antes que la zona de soltar | fallo menor | nuevo |
| Zona de soltar | 280 px con recientes y 420 sin ellos, borde de trazos 1,5 `#6B6B72`, fondo `papel-hoja`, **icono de 48 px**, título en **Fraunces 22 `#121A45`** | Alturas de 278 y 418, correctas. **Sin icono**, título en Segoe semibold y fondo transparente | fallo | nuevo |
| Subtítulo de la zona | «o elige un archivo · también con clic derecho → Firmar con FIRMATH» | Solo «o elige un archivo», con el «o» pegado y descolgado | fallo (en el texto falta lo del clic derecho; si se quitó la integración con el Explorador, sería desviación) | nuevo |
| Estado vacío | «Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva.» | Idéntico | ok | — |
| «Firmados hace poco» | 15/600. Tarjeta `papel-hoja` con borde, filas de 56 px, columnas de 120 px | Igual: filas de unos 56 px y columnas «Página 1» / «Hoy, 13:55» | ok | — |
| Tarjeta sin certificado | (no existe) | «Sin certificado predeterminado / Importa un certificado para firmar.» con «+» | mejora | — |

### 2.5 Colocar — `A/05b-colocar-con-firma.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Barra de pasos | 64 px: archivo a la izquierda, pasos ✓ Abrir — **2 Colocar** — 3 Firmar en el centro, «Cancelar» a la derecha | Idéntica, 64 px | ok | — |
| Miniaturas | Columna de 148 px, relleno de 20/24, 84 × 112, la actual con borde de 2 px `tinta` | 83 × 108 y borde correcto, pero **la primera miniatura toca la línea superior** (no hay relleno de 20 px) | fallo menor | nuevo |
| Texto de estado | «Haz clic donde quieres que aparezca tu firma» / «Firma colocada en la página 3…» | «Tu firma ya está colocada en la página 1, donde la pusiste la última vez. Puedes moverla o cambiar su tamaño.» | mejora (estado de colocación recordada) | — |
| Hoja | 468 × 640, centrada, `sombra-hoja` | Centrada en su columna, escalada al alto disponible, con sombra | ok | — |
| Firma colocada | Borde de 1,5 `tinta`, fondo `tinta-lavada` al 45 %, tiradores cuadrados de 8 px, papelera de 32 px encima | Igual, pero con tiradores **redondos** | fallo menor | nuevo |
| Panel «Tu firma» | 300 px, relleno de 24 | 299 px. «Tu firma» queda a unos **75 px lógicos** del borde superior en lugar de 24 | fallo menor | nuevo |
| Casilla «Firmar sin que se vea…» | Casilla alineada arriba con el texto | Casilla centrada en vertical frente a un texto de 4 líneas | fallo menor | nuevo |
| Continuar / Atrás | Primario a todo el ancho; «Atrás» como enlace centrado | Igual. «Atrás» en `#121A45` | ok | — |
| Ver firmas desde Colocar | — | — | ya cubierto | #24 |

### 2.6 Confirmar — `A/06a-confirmar.png`, `A/06b-confirmar-error.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Barra de pasos | La misma barra de 64 px de Colocar: ✓ Abrir, ✓ Colocar, **3 Firmar** y «Cancelar» | **Falta.** En su lugar, el antetítulo «Paso 3 de 3». No hay Cancelar | fallo | nuevo |
| Columna | 680 px, centrada | 616 px, centrada | fallo menor | nuevo |
| Título y entradilla | «Revisa y firma» / «Después de firmar, el documento ya no se puede cambiar. Este es el último momento para ajustar algo.» | Idénticos | ok | — |
| Estructura | **Una tarjeta** con sombra: resumen, separador, Certificado, Contraseña y Guardar como | Resumen suelto, tarjeta aparte para el certificado y campos fuera de cualquier tarjeta | fallo | nuevo |
| Resumen | «Firmarás **Contrato…pdf** en la página 3, con el certificado de **María Pérez Díaz**.» Solo en negrita el archivo y el nombre | **Toda la frase en negrita** | fallo | nuevo |
| Certificado | Fila con aspecto de campo, de 48 px: icono, «Nombre · Emisor», «Vigente hasta 14/03/2028» y «Elegir otro» | Tarjeta con la etiqueta «Certificado» dentro, nombre y «Emitido por…» en negrita en dos líneas, y «Vigente hasta…» debajo, **sin icono** | fallo | #27 (nombre del emisor) / nuevo |
| Contraseña | Campo de 44 px | 32 px | fallo | nuevo |
| Guardar como | Campo de 40 px, «En Documentos\Firmados. Tu original sigue igual.» | 32 px, «En FIRMATH\Firmados. Tu original sigue igual.» | fallo (alto) / desviación aceptada (carpeta) | nuevo |
| «Firmar documento» | 44 px, relleno de 28, 15/600, siempre habilitado | **32 px**, deshabilitado y gris con el campo vacío | fallo | nuevo |
| Error | Borde `lacre` y línea `lacre` bajo el campo | InfoBar rosa. Empuja el contenido y **«Firmar documento» queda fuera de la ventana a 1280 × 800**; la ayuda de «Guardar como» sale cortada por el borde inferior | fallo | nuevo |
| Estado «Firmando…» | Botón con indicador giratorio y «Firmando…» | Sin captura | no verificable | — |

### 2.7 Firmado — `A/07-firmado.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Estructura | **Dos columnas**, márgenes de 112 y separación de 72: hoja de 400 × 300 a la izquierda, texto a la derecha, todo centrado en vertical | **Una columna centrada** en la mitad superior, con unos 300 px lógicos vacíos debajo | fallo | nuevo |
| Ilustración | Hoja blanca de 400 × 300 con la firma, línea y «Por el prestador», y **sello circular** de 104 px con check, «FIRMADO» y «y válido» | Tarjeta de 240 × 150 px lógicos con 3 líneas, un garabato y un **sello rectangular** girado que tapa el trazo. Sin «Por el prestador» | fallo (forma); el texto del sello lo cubre #31 | #31 / nuevo |
| Título | «Firmado.» Fraunces 400, **56 px** | La «F» mide unos 29 px lógicos, lo que da un cuerpo de unos 42 px. Más pequeño y más grueso | fallo | nuevo |
| Texto | «Guardamos una copia nueva; tu original sigue igual.» 17 px | Idéntico, centrado | ok | — |
| Archivo | Tarjeta `papel-hoja` con borde: nombre 15/600 y metadatos de 13 px | Mismos datos, **sin tarjeta** | fallo | nuevo |
| Metadatos | «Documentos\Firmados · María Pérez Díaz · 10/11/2026, 18:24» | «FIRMATH\Firmados · … · 02/12/2026, 14:09» | desviación aceptada (carpeta) | — |
| Botones | 44 px; «Abrir PDF» con icono de documento, «Mostrar en la carpeta» con icono de carpeta, «Firmar otro» | 32 px y **sin iconos** | fallo | nuevo |
| Nota | «Si cambias algo en el PDF firmado, la firma deja de respaldarlo.» | Idéntica | ok | — |

### 2.8 Verificar — `A/08a-verificar-vacio.png`, `A/08b-verificar-no-comprobada.png`, `A/08c-verificar-detalles.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Vacío | (el diseño solo trae «con firmas» y «sin firmas») | Título centrado sin contenido; «Abrir otro PDF» no se ve a 1280 y sale cortado maximizada | ya cubierto | #30 |
| Encabezado | Título y «[icono] archivo · resumen» 15 px; «Abrir otro PDF» secundario de 40 px, relleno de 18, 600 | Igual. El botón mide **30 px** y el texto va en peso normal | fallo | nuevo |
| Márgenes | Relleno de 36/48 | 62 px lógicos a la izquierda y **36 a la derecha** | fallo menor | nuevo |
| Tarjeta de firma | Borde `pliegue`, radio 8, relleno de 16/20, icono de 36 px en círculo con borde de 1,5 en `ambar` y palabra «No comprobada» 15/600 en grafito | Fiel; el ámbar del círculo es correcto | ok | — |
| Texto de la firma | «No pudimos comprobar si el certificado de … sigue activo. Conéctate para confirmarlo.» | «El certificado de … es de una autoridad que FIRMATH no reconoce, así que no podemos confirmar esta firma.» Es otro caso real | desviación aceptada (otra causa) | #23 (revocación en línea) |
| Enlace de detalles | «Detalles técnicos», 13 px, subrayado | 15 px aprox., sin subrayar | fallo menor | nuevo |
| Detalles técnicos | Fondo `papel`, monoespaciada de 12 px, columna de 180, etiquetas en `#6B6B72` y **valores en grafito** | Monoespaciada y columna de unos 180 + 12, correctas. **Los valores también salen en `#6B6B72`**. «Emisor (CN)» pasa a «Autoridad de certificación», en dos líneas | fallo menor / #27 | #27 / nuevo |

### 2.9 Certificados (Mis certificados) — `A/09-mis-certificados.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Encabezado | Título, subtítulo de 15 px `#6B6B72` y «+ Añadir certificado» primario de 40 px | Textos idénticos. Subtítulo en grafito. Botón de **31 px** | fallo menor | nuevo |
| Rejilla | 2 columnas, separación de 16 | 2 columnas de unos 936 px lógicos en total; a 1024 pasa a 1 columna | ok / mejora | — |
| Nombre | **Fraunces 20 `#121A45`** | Segoe semibold de unos 20 px en grafito | fallo | nuevo |
| Línea de tipo | «Persona natural · Softel» | «Persona natural · Emitido por …» | ya cubierto | #27 |
| Estado | «**Vigente.**» en `sello-valido` `#2E6B4F` 600 | «**Vigente.**» en **grafito** `#2A2A2E`; solo el check es verde | fallo | nuevo |
| Tarjeta predeterminada | Píldora «Predeterminado» (`tinta-lavada`, 12/600) y fila «Quitar» con separador | Píldora correcta. **La fila de acciones y el separador no se ven, y se recorta el trazo inferior de la «g» de «Vigente»**: las tarjetas tienen el mismo alto y el nombre ocupa 2 líneas. A 1024, en una columna, la fila sí aparece | fallo (recorte) | nuevo |
| Acciones | Enlaces subrayados, «Quitar» en `lacre` | Sin subrayar; el color lacre es correcto | fallo menor | nuevo (confirmación: #25) |
| Estados «vence pronto» y «vencido» | Borde ámbar de 1,5 / nombre en `#6B6B72` | Sin captura | no verificable | #26 relacionado |

### 2.10 Ajustes — `A/10-ajustes.png`

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Alineación | Panel alineado a la izquierda con el título, relleno de 48, **ancho máximo de 760** | Panel **centrado** de 694 px lógicos, con 173 a la izquierda y 166 a la derecha. El título sigue al panel | fallo | nuevo |
| Carpeta | «Carpeta de los documentos firmados» · ruta · «Cambiar» secundario de 36 px | Igual, botón de unos 31 px; la ruta es `…\FIRMATH\Firmados` | desviación aceptada (carpeta) | — |
| Sufijo | «Añadir al nombre del archivo» · «Contrato.pdf → Contrato_firmado.pdf» · campo de 160 × 36 | Igual; campo de 32 px | fallo menor | nuevo |
| Tema: posición | Selector **en la misma fila**, a la derecha | Selector **debajo** de la descripción, a la izquierda | fallo menor | nuevo |
| Tema: color | Opción elegida en `tinta` `#1E2C6E` con texto blanco 600 | Opción elegida en **`#3D4C9B` (tinta-media)**, texto de peso normal | fallo | nuevo |
| Opciones del tema | Claro / Oscuro / Como Windows | Igual. Está previsto quitar Oscuro | ya cubierto | #35, #2 |
| Interruptores | Palabra «Activado»/«Desactivado» **a la izquierda** del interruptor de 40 × 20; activado en `tinta` | ToggleSwitch de Fluent con la palabra a la derecha; color activado `#1E2C6E` correcto | desviación aceptable | — |
| «Firmar desde el Explorador» | Fila con interruptor | **No está** | fallo (o desviación si se descartó; no hay ADR) | nuevo |
| «Comprobar certificados en línea» | Activado | Desactivado | ya cubierto | #23 |
| «Añadir sello de tiempo» y «Dirección del servicio de sellado» | No existen | Interruptor y campo vacío **sin texto de ejemplo** | mejora (función nueva); falta el texto de ejemplo del campo | nuevo (menor) |
| Pie | «Editar mi firma» y «FIRMATH 1.0 de ATHENDAT · firmath.cu» | **No se ve a 1280 × 800.** Maximizada asoma el borde de una segunda tarjeta en y ≈ 1003 px. Hay que desplazarse y no se ve barra | fallo (por descubrir) | nuevo |

### 2.11 Estados (estados de error)

Solo se capturó «Contraseña incorrecta», en Importar y en Confirmar.

| Punto | Diseño | App | Categoría | Issue |
|---|---|---|---|---|
| Patrón | «Siempre en la pantalla donde ocurren… Una frase, icono más palabra, y una salida» | Se cumple: InfoBar en línea con palabra, frase y botón | ok | — |
| Caja | Fondo blanco `#FFFFFF`, borde de 1 px `lacre` (`ambar` en los avisos), radio 6 | Fondo **`#FDE7E9`** sin borde lacre, radio de unos 4 | fallo | nuevo |
| Icono | Círculo de trazo con X en `lacre` | Círculo **relleno** rojo de Fluent | fallo menor | nuevo |
| Palabra | «Contraseña incorrecta» 14/600 en **`lacre`** | En negro `#1B1819` | fallo | nuevo |
| Salida | Botón secundario «Volver a escribirla», 36 px | Botón secundario de unos 32 px | fallo menor | nuevo |
| Otros 5 estados | Certificado vencido o revocado, PDF protegido, PDF dañado, sin permiso para guardar, No comprobada | Sin captura (No comprobada sí, como tarjeta de Verificar) | no verificable | — |

---

## 3. Responsive: el panel central a cada tamaño

Márgenes medidos en px lógicos desde el borde de la barra lateral, o desde el de la ventana si no hay barra, hasta el contenido.

### Mesa — `A/04b`, `M/04-mesa.png`, `S/04-mesa.png`

| Tamaño | Ancho del panel | Margen izq. / der. | Qué se rompe |
|---|---|---|---|
| 1024 × 640 | 712 (llena) | 33 / 32 | Centrado. La 3.ª fila de recientes queda bajo el borde y no se ve barra de desplazamiento. El enlace a Verificar acaba 15 px antes que la zona |
| 1280 × 800 | 815 | **203 / 14** | **Descentrado**: el panel se pega al borde derecho y deja un hueco vacío junto a la barra |
| Maximizada | 815 (no crece) | **338 / 150** | Sigue desplazado unos 94 px a la derecha del centro y no se estira |

El desplazamiento es el mismo (unos 94 px lógicos) a 1280 y maximizada: parece un margen izquierdo de más, no un centrado mal calculado.

### Verificar — `A/08a`, `A/08b`, `M/08a`, `S/08a`

| Tamaño | Panel | Qué se rompe |
|---|---|---|
| 1024 × 640 (vacío) | Título a la izquierda (33 px) y «Abrir otro PDF» visible | Sin estado vacío (#30) |
| 1280 × 800 (vacío) | Título **centrado** y sin botón | #30. Además el título cambia de sitio entre el estado vacío y el que tiene documento |
| 1280 × 800 (con firma) | Unos 935 de ancho, 62 / 36 | Margen derecho más estrecho que el izquierdo |
| Maximizada (vacío) | Título centrado, botón **cortado en el borde derecho** | #30 |

### Mis certificados — `A/09`, `M/09`, `S/09`

| Tamaño | Panel | Qué se rompe |
|---|---|---|
| 1024 × 640 | 1 columna, 33 / 33 | Bien: aparece la fila «Quitar» de la tarjeta predeterminada |
| 1280 × 800 | 2 columnas, 936, 49 / 48 | **Tarjeta derecha recortada** (falta «Quitar» y se corta la «g») |
| Maximizada | 2 columnas, 936 (ancho máximo), 184 / 183, centrado | Mismo recorte. Por lo demás, buen comportamiento |

### Ajustes — `A/10`, `M/10-ajustes.png`, `S/10-ajustes.png`

| Tamaño | Panel | Qué se rompe |
|---|---|---|
| 1024 × 640 | 694, 45 / 38 | Corta en «Añadir sello de tiempo»; el resto, por debajo, sin barra visible |
| 1280 × 800 | 694, **173 / 166**, centrado | No se ve el pie (Editar mi firma y la versión) |
| Maximizada | 694, 309 / 300, centrado | Asoma una segunda tarjeta en el borde inferior |

En las tres el diseño pide el panel alineado a la izquierda con 760 de máximo.

### Importar — `B/02`, `A/02-*`, `M/02-importar-listo.png`, `S/02-importar-listo.png`

| Tamaño | Columna | Qué se rompe |
|---|---|---|
| 1024 × 640 | 576, 232 / 201 | 16 px a la derecha del centro. Cabe entero |
| 1280 × 800 | 576, 360 / 329 | Ídem |
| Maximizada | 576, 496 / 463 | Ídem. La columna no crece (ni debe); el diseño pide 640 |

### Crear firma — `A/03-*`, `M/03-crear-firma.png`, `S/03-crear-firma.png`

| Tamaño | Panel | Qué se rompe |
|---|---|---|
| 1024 × 640 | Llena, 33 / 32 | **La nota de Imagen corta «con tu»** en lugar de partir la línea. «Lugar» queda en el borde, y «Logo», «Atrás» y «Guardar firma» quedan fuera de la vista |
| 1280 × 800 | Unos 1115; 90/60 (Escribir) o **122/28 (Imagen)** | Descentrado y con un salto de 32 px al cambiar de pestaña. Las muestras de letra salen truncadas |
| Maximizada | 1115 (no crece), 258 / 162 | Unos 48 px a la derecha del centro |

### Colocar — `A/05b`, `M/05-colocar.png`, `S/05-colocar.png`

| Tamaño | Panel | Qué se rompe |
|---|---|---|
| 1024 × 640 | Hoja escalada (unos 326 de ancho), centrada; panel de 298 | **«Continuar» se reduce a una línea de 2 px** encima de «Atrás»: el primario no se ve ni se puede pulsar. El texto de estado pasa a 2 líneas (bien) |
| 1280 × 800 | Hoja de unos 466 × 602, centrada | Bien |
| Maximizada | Hoja de unos 484 × 626, centrada y escalada al alto | Bien: es la única pantalla que aprovecha el tamaño |

### Confirmar — `A/06a`, `A/06b`, `M/06-confirmar.png`, `S/06-confirmar.png`

| Tamaño | Columna | Qué se rompe |
|---|---|---|
| 1024 × 640 | 616, centrada | Se ve la barra de desplazamiento, pero **«Guardar como» y «Firmar documento» quedan bajo el borde** |
| 1280 × 800 | 616, centrada | Con el error, «Firmar documento» queda fuera de la vista y la ayuda sale cortada |
| Maximizada | 616, centrada | Bien; mucho aire debajo |

Bienvenida, Aceptación y Firmado solo se capturaron a 1280 × 800.

---

## 4. Propuesta de issues nuevos

### Issue A — Windows: el panel central no se centra ni usa un ancho común

Cada pantalla resuelve el ancho a su manera. La Mesa se desplaza unos 94 px lógicos a la derecha (203 / 14 a 1280) y no crece al maximizar. Crear firma también se desplaza (122 / 28 en Imagen) y salta 32 px al cambiar de pestaña. Importar está 16 px a la derecha del centro. Ajustes va centrado cuando el diseño lo alinea a la izquierda. Verificar tiene márgenes de 62 / 36.

- [ ] Hay una regla única para las pantallas de primer nivel: relleno de 48–56 px, contenido alineado a la izquierda junto a la barra y ancho máximo de lectura común (el diseño usa 936 en Mesa y Mis certificados y 760 en Ajustes), o centrado en el área principal. La regla se deja escrita.
- [ ] La Mesa a 1280 × 800 tiene márgenes izquierdo y derecho iguales (± 2 px) o se ajusta a la regla.
- [ ] La Mesa y Crear firma maximizadas no se desplazan del centro del área principal.
- [ ] Crear firma no se mueve en horizontal al cambiar entre Dibujar, Escribir e Imagen.
- [ ] La columna de Importar queda centrada (± 2 px) y mide 640 px, y la de Confirmar, 680.
- [ ] Ajustes sigue la regla (diseño: alineado a la izquierda, 760 de máximo).

Capturas: `A/04-mesa.png`, `A/04b-mesa-con-recientes.png`, `M/04-mesa.png`, `S/04-mesa.png`, `A/03-crear-firma-escribir.png`, `A/03-crear-firma-imagen.png`, `M/03-crear-firma.png`, `A/10-ajustes.png`, `M/10-ajustes.png`, `B/02-importar-vacio.png`, `A/08b-verificar-no-comprobada.png`.

### Issue B — Windows: contenido recortado o inalcanzable al encoger la ventana

A 1024 × 640, «Continuar» de Colocar se reduce a una línea y no se puede pulsar. Las tarjetas de Mis certificados tienen el mismo alto y recortan la tarjeta predeterminada. La nota de Imagen corta el texto. Varias pantallas dejan el botón principal fuera de la vista sin barra de desplazamiento visible.

- [ ] En Colocar, «Continuar» mide al menos 40 px de alto y se puede pulsar a 1024 × 640; si falta sitio, el panel de la derecha se desplaza.
- [ ] Las tarjetas de Mis certificados crecen con su contenido: se ven el separador y «Quitar» en la tarjeta predeterminada, y la «g» de «Vigente» no se corta, a 1280 y maximizada.
- [ ] La nota «Una imagen no es una firma digital…» parte la línea dentro de su tarjeta a 1024 × 640.
- [ ] Las muestras de letra de Escribir no cortan el nombre con «…»: lo ajustan, lo reducen o muestran nombre y primer apellido, como el diseño.
- [ ] Crear firma, Confirmar (también con el error) y Ajustes se pueden desplazar con rueda y teclado hasta el botón principal o el pie a 1024 × 640 y a 1280 × 800.

Capturas: `S/05-colocar.png`, `A/09-mis-certificados.png`, `M/09-mis-certificados.png`, `S/09-mis-certificados.png`, `S/03-crear-firma.png`, `A/03-crear-firma-escribir.png`, `A/06b-confirmar-error.png`, `S/06-confirmar.png`, `A/10-ajustes.png`.

### Issue C — Windows: botones, campos y estados con el estilo de Fluent en lugar del sistema Papel

Los controles salen con los valores por defecto de WinUI. Los botones miden 32 px con texto normal, los campos 32 px, el deshabilitado es gris con texto blanco, la opción de tema elegida va en tinta-media, el elemento activo de la barra no usa tinta-lavada y los errores salen con el InfoBar rosa.

- [ ] Primario y secundario miden 40 px (44 en Bienvenida, Confirmar y Firmado), radio 6, texto 14–15/600; primario en `tinta` con texto `sobre-tinta`; secundario en `papel-hoja` con borde `grafito-suave`.
- [ ] El botón deshabilitado usa fondo `pliegue` `#E4DED2` y texto `grafito-suave` `#6B6B72`.
- [ ] Los campos miden 40 px (44 la contraseña de Confirmar), con borde de 1 px `grafito-suave` y radio 6; en error, el borde pasa a `lacre`.
- [ ] Los errores en pantalla siguen Estados: fondo blanco o `papel-hoja`, borde de 1 px `lacre` (`ambar` en avisos), palabra en `lacre` y icono de trazo.
- [ ] La barra lateral marca el destino activo con fondo `tinta-lavada` y texto `tinta` 600, y tiene borde derecho `pliegue`.
- [ ] La opción de tema elegida usa `tinta` `#1E2C6E`.
- [ ] «Atrás» es un enlace a la izquierda del pie en Importar, Crear firma y Confirmar.
- [ ] Los enlaces usan `tinta` y van subrayados donde el diseño lo hace (zonas de soltar y «Detalles técnicos»).
- [ ] Ajustes pone el selector de tema en la misma fila que su etiqueta.

Capturas: `B/00-aceptacion.png`, `A/02-importar-contrasena.png`, `A/02-importar-error.png`, `A/06a-confirmar.png`, `A/06b-confirmar-error.png`, `A/10-ajustes.png`, `A/04-mesa.png`, `A/07-firmado.png`.

### Issue D — Windows: zonas de soltar sin icono ni título del diseño, y «o elige…» mal compuesto

Las zonas de soltar de la Mesa y de Importar no tienen icono, el título va en Segoe y no en Fraunces (Mesa), el fondo es transparente, y el «o» sale pegado al enlace y descolgado. Falta el texto del clic derecho.

- [ ] La Mesa muestra el icono de 48 px y el título «Arrastra aquí el PDF que quieres firmar» en Fraunces 22 `#121A45`, sobre fondo `papel-hoja`.
- [ ] Importar muestra el icono de tarjeta de 40 px, sobre fondo `papel-hoja`, con 640 × 260.
- [ ] «o elige un archivo» y «o elige el archivo · .p12 o .pfx» se leen como una sola línea con espacios y la misma línea base.
- [ ] La Mesa añade «· también con clic derecho → Firmar con FIRMATH», o se quita del diseño si la integración con el Explorador no entra en la 1.0 (ver la fila que falta en Ajustes).

Capturas: `B/01b-tras-atras.png`, `A/04-mesa.png`, `B/02-importar-vacio.png`.

### Issue E — Windows: Confirmar y Firmado no siguen la estructura del diseño

Confirmar pierde la barra de pasos con Cancelar, separa en bloques lo que el diseño agrupa en una tarjeta y pone toda la frase en negrita. Firmado pasa de dos columnas a una, con una ilustración más pequeña, un sello rectangular y botones sin iconos.

- [ ] Confirmar muestra la barra de pasos de Colocar (✓ Abrir, ✓ Colocar, 3 Firmar) con el nombre del archivo y «Cancelar».
- [ ] Confirmar agrupa resumen, certificado, contraseña y «Guardar como» en una tarjeta `papel-hoja` con `sombra-hoja`.
- [ ] En el resumen solo van en negrita el nombre del archivo y el titular.
- [ ] La fila del certificado lleva el icono de tarjeta y una sola línea «Titular · Emisor», como el diseño.
- [ ] Firmado usa dos columnas centradas en vertical: hoja de 400 × 300 con firma, «Por el prestador» y sello circular de 104 px a la izquierda; texto a la derecha.
- [ ] «Firmado.» va en Fraunces 56/400.
- [ ] El archivo y sus datos van en una tarjeta `papel-hoja` con borde.
- [ ] «Abrir PDF» y «Mostrar en la carpeta» llevan sus iconos.

Capturas: `A/06a-confirmar.png`, `A/06b-confirmar-error.png`, `M/06-confirmar.png`, `A/07-firmado.png`.

### Issue F — Windows: textos, tipografía y colores que se apartan del diseño

Son diferencias pequeñas pero muchas.

- [ ] Los títulos h1 usan Fraunces 400 (o 500, como el token `titulo`); hoy se ven en semibold.
- [ ] El antetítulo de Bienvenida va en mayúsculas («BIENVENIDA»). El párrafo queda alineado con el título. Los dos iconos de «Qué necesitas» son distintos (tarjeta y llave). El sello no tapa la firma.
- [ ] El pie de Bienvenida dice «FIRMATH de ATHENDAT» con FIRMATH en Fraunces `tinta`, sin el violeta `#3A0CA3`.
- [ ] Crear firma muestra «Configuración inicial · 2 de 2». Marca por defecto Nombre, Fecha y hora y Lugar. Las pistas de Motivo («Ej.: Conforme») y Lugar se muestran. La vista previa incluye el bloque «Firmado digitalmente…».
- [ ] «Certificado listo» va en `sello-valido`, 14/600 y con el icono en círculo. El titular va en Fraunces 20 y los datos en rejilla de 2 × 2, como el diseño.
- [ ] En Mis certificados, el nombre va en Fraunces 20 `#121A45` y la palabra «Vigente.» en `sello-valido`.
- [ ] Los subtítulos de Mesa y de Mis certificados van en `grafito-suave`.
- [ ] En los detalles técnicos de Verificar, los valores van en `grafito`.
- [ ] Las miniaturas de Colocar tienen 20 px de relleno arriba. «Tu firma» queda a 24 px del borde. La casilla «Firmar sin que se vea…» se alinea con la primera línea. Los tiradores son cuadrados.
- [ ] El campo «Dirección del servicio de sellado» tiene texto de ejemplo.
- [ ] Se decide si «Firmar desde el Explorador» vuelve a Ajustes o se quita del diseño.

Capturas: `B/01-bienvenida.png`, `A/03-crear-firma-escribir.png`, `A/02-importar-listo.png`, `A/09-mis-certificados.png`, `A/04-mesa.png`, `A/08c-verificar-detalles.png`, `A/05b-colocar-con-firma.png`, `A/10-ajustes.png`.

### Aparte: las capturas de la prueba de aceptación

Más que un issue de la app, es una tarea para el generador de capturas:
- [ ] `03-crear-firma-dibujar` captura la pestaña Dibujar.
- [ ] `05a-colocar-sin-firma` captura una colocación vacía, sin la posición recordada.
- [ ] Hay capturas de Firmando…, Verificar sin firmas, firma válida, documento modificado, certificado que vence pronto o vencido, y Bienvenida y Firmado a 1024 × 640 y maximizadas.
