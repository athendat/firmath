# Rediseño de las pantallas de Windows (WinUI 3), etapa 1

Status: ready-for-agent

## Problem Statement

La app de Windows de FIRMATH funciona, pero no se siente del todo una app de Windows 11:

- Los tres temas, incluido el que sigue al sistema, pintan la paleta Papel, con Mica teñido de papel. Quien tiene Windows en su color de acento y con sus materiales ve FIRMATH como algo ajeno.
- La Mesa es la única pantalla principal. Verificar es un enlace al final de la Mesa, y para llegar a Mis certificados o a Ajustes hay que reconocer una píldora y un engranaje. Cada una de esas pantallas obliga a "Volver a la Mesa".
- El arranque muestra una ventana pequeña de bienvenida que no se parece al arranque de las apps de escritorio modernas. Después, la ventana principal no abre maximizada.
- Hay detalles del diseño "FIRMATH — Pantallas" que la app todavía no sigue: la Mesa envuelta en una tarjeta, filas bajas en "Firmados hace poco", el tema elegido con tres botones de opción y errores sin botón de salida.

## Solution

FIRMATH en Windows adopta el diseño "FIRMATH — Pantallas" (11 pantallas) y un tercer tema verdaderamente nativo:

- **Splash:** al abrir, la app ocupa toda la ventana maximizada con un splash sobre Mica. Muestra el logo de FIRMATH en el centro y, abajo y discreto, "Desarrollado por ATHENDAT". Se mantiene al menos 2 s y se funde en la app sin que una ventana salte a otra.
- **Tema Como Windows:** sustituye a "Del sistema". El tema por defecto es Papel. Usa los colores, el color de acento y los materiales de Windows 11, claro u oscuro según el sistema, y conserva la tipografía de FIRMATH. Papel y Papel nocturno se quedan exactamente como están.
- **Barra lateral:** Firmar, Verificar, Mis certificados y Ajustes, con la tarjeta del certificado predeterminado al pie. Se oculta durante la configuración inicial y el flujo de firma (ADR 0004).
- **Retoques del diseño:** en la Mesa, Ajustes y los estados de error.

MAUI (Android) queda para la etapa 2.

## User Stories

### Arranque y ventana

1. Como usuario, quiero que al abrir FIRMATH la ventana ocupe la pantalla con el logo de FIRMATH en el centro, para saber al instante que la app está arrancando.
2. Como usuario, quiero ver abajo, discreto, "Desarrollado por ATHENDAT", para saber quién hace la app sin que distraiga.
3. Como usuario, quiero que el splash dure lo suficiente para verlo (al menos 2 s), para que no parpadee.
4. Como usuario, quiero que el splash no tenga versión ni barra de progreso, para que se vea limpio.
5. Como usuario con un equipo lento, quiero ver un indicador de progreso pequeño si el arranque pasa de 3 s, para saber que la app no se ha colgado.
6. Como usuario, quiero que el splash se funda con la app en la misma ventana, para no ver una ventana que desaparece y otra que aparece.
7. Como usuario, quiero que el splash no muestre nunca un fotograma negro, para que el arranque se vea cuidado.
8. Como usuario en tema claro, quiero que el splash sea claro y el logo y el crédito se vean oscuros, para que la transición a la app sea continua.
9. Como usuario en tema oscuro, quiero que el splash sea oscuro con el logo y el crédito claros, para que se lea bien.
10. Como usuario con "Efectos de animación" desactivados en Windows, quiero que el splash aparezca y desaparezca sin animar, para respetar mi preferencia.
11. Como usuario, quiero que si el arranque falla vea el error en la propia ventana, con una forma de cerrarla, para no quedarme mirando el splash sin saber qué pasa.
12. Como usuario, quiero que FIRMATH abra maximizada la primera vez, para aprovechar la pantalla.
13. Como usuario que cambió el tamaño de la ventana, quiero que FIRMATH vuelva a abrir con ese tamaño y posición, para no tener que ajustarla cada vez.
14. Como usuario que la dejó maximizada, quiero que vuelva maximizada.
15. Como usuario que desconectó un monitor, quiero que la ventana no se abra fuera de la pantalla visible, para poder usarla.

### Tema Como Windows

16. Como usuario, quiero que en Ajustes el tercer tema se llame "Como Windows", para entender que la app se ve como mi Windows.
17. Como usuario nuevo, quiero que Papel (claro) sea el tema por defecto; "Como Windows" queda como opción en Ajustes.
18. Como usuario que antes tenía "Del sistema", quiero seguir en el tercer tema tras actualizar, ahora llamado "Como Windows", para no perder mi elección.
19. Como usuario de Windows 11 con "Como Windows", quiero que el fondo de la ventana sea Mica sin tinte, para que se vea como las apps del sistema.
20. Como usuario con "Como Windows", quiero que superficies, textos y bordes usen los colores de Windows, para que la app sea coherente con el resto del sistema.
21. Como usuario con "Como Windows", quiero que botones primarios, selección de la barra lateral, interruptores y foco usen mi color de acento de Windows, para sentir la app como mía.
22. Como usuario que cambia su color de acento en Windows, quiero que FIRMATH lo siga sin reiniciar.
23. Como usuario con "Como Windows", quiero que FIRMATH pase de claro a oscuro cuando lo hace Windows, sin reiniciar.
24. Como usuario con "Como Windows", quiero que las tarjetas usen el relleno de tarjeta del sistema sobre Mica, como en Configuración de Windows.
25. Como usuario con "Como Windows", quiero que menús, desplegables, información emergente y diálogos usen Acrylic, como en Windows 11.
26. Como usuario con "Como Windows", quiero que los títulos sigan en la tipografía de FIRMATH (Fraunces) y el resto en Segoe UI Variable, como hoy, para reconocer la marca.
27. Como usuario con "Como Windows", quiero que la tinta de mi firma siga en azul en las vistas previas y en el PDF, porque la apariencia es parte del documento, no de la interfaz.
28. Como usuario, quiero que el documento se vea siempre con sus colores reales, en cualquier tema.
29. Como usuario de Windows 10 con "Como Windows", quiero un fondo sólido del sistema en lugar de Mica, para que la app se vea bien aunque no haya Mica.
30. Como usuario con Papel o Papel nocturno, quiero que la app se vea exactamente como hoy, con su Mica teñido de papel.
31. Como usuario, quiero elegir el tema con un control segmentado (Claro | Oscuro | Como Windows), para ver de un vistazo cuál está activo.
32. Como usuario, quiero que el cambio de tema se aplique al instante y se guarde, como hoy.
33. Como usuario de lector de pantalla, quiero que el control segmentado anuncie cada opción y cuál está elegida.

### Barra lateral y navegación

34. Como usuario, quiero una barra lateral con Firmar, Verificar, Mis certificados y Ajustes, cada uno con su icono, para llegar a cualquiera con un clic.
35. Como usuario, quiero que la barra marque en qué sección estoy.
36. Como usuario, quiero ver al pie de la barra mi certificado predeterminado, con el titular y hasta cuándo es vigente, para saber con qué voy a firmar.
37. Como usuario con un certificado que vence pronto, quiero que la tarjeta lo avise como hoy lo hace la píldora de la Mesa.
38. Como usuario, quiero que la tarjeta del certificado me lleve a Mis certificados.
39. Como usuario sin certificado predeterminado, quiero que la tarjeta me invite a importar uno.
40. Como usuario, quiero que Firmar sea la sección inicial al abrir la app (la Mesa).
41. Como usuario, quiero que al cambiar de sección no se acumulen pantallas detrás, para que "atrás" no me lleve por un camino extraño.
42. Como usuario en la configuración inicial (Bienvenida, Importar certificado, Crear mi firma), quiero que no se vea la barra lateral, para concentrarme en terminarla.
43. Como usuario en el flujo de firma (Colocar, Confirmar, Firmado), quiero que no se vea la barra lateral, para concentrarme en firmar, con "Cancelar" y "Atrás" como hoy.
44. Como usuario que termina de firmar, quiero que "Firmar otro" me devuelva a la Mesa con la barra lateral.
45. Como usuario que abre un PDF con "Firmar con FIRMATH" desde el Explorador, quiero ir directo al flujo de firma, sin barra lateral.
46. Como usuario con una ventana estrecha, quiero que la barra se compacte a solo iconos, para que el contenido siga cabiendo.
47. Como usuario de teclado, quiero recorrer la barra con Tab y las flechas y activar con Enter.
48. Como usuario de lector de pantalla, quiero que la barra se anuncie como navegación de secciones.
49. Como usuario, quiero que Ajustes, Verificar y Mis certificados ya no tengan "Volver a la Mesa", porque la barra lo hace innecesario.

### Mesa

50. Como usuario, quiero que la Mesa diga "Firmar un documento" y debajo "Paso 1 de 3 · Abre el PDF", para saber dónde estoy en el proceso.
51. Como usuario, quiero que el título y la zona de arrastre vayan directamente sobre el fondo, sin tarjeta alrededor, como en el diseño.
52. Como usuario que recibió un PDF firmado, quiero ver junto al título "¿Recibiste un PDF firmado? Verifícalo", para llegar a Verificar sin buscar.
53. Como usuario con documentos firmados hace poco, quiero una zona de arrastre más baja (280 px) y la lista debajo.
54. Como usuario sin documentos recientes, quiero una zona de arrastre más alta (420 px) y un texto que explique que aquí verá lo que firme y que el original nunca se toca.
55. Como usuario, quiero que cada fila de "Firmados hace poco" mida 56 px y muestre el icono, el nombre, dónde quedó la firma ("Página 3" o "Sin firma visible") y cuándo.
56. Como usuario, quiero que al pulsar una fila reciente se abra ese documento en Verificar.
57. Como usuario, quiero que la Mesa ya no muestre la píldora del certificado ni el engranaje, porque están en la barra lateral.

### Ajustes

58. Como usuario, quiero que Ajustes sea una sola superficie de hasta 760 px de ancho con filas separadas por una línea fina, como en el diseño.
59. Como usuario, quiero conservar todos los ajustes de hoy: carpeta de los firmados, sufijo, recordar dónde coloco la firma, comprobar en línea y sello de tiempo con su dirección.
60. Como usuario, quiero un enlace "Editar mi firma" al pie de Ajustes.
61. Como usuario, quiero ver al pie "FIRMATH 0.1.0 de ATHENDAT", con la versión real.

### Estados de error

62. Como usuario, quiero que cada error aparezca en la pantalla donde ocurre, nunca en una ventana emergente, como hoy.
63. Como usuario, quiero que cada error tenga un título corto, una frase que explique qué pasó y un botón que me saque del problema.
64. Como usuario que escribe mal la contraseña, quiero "Contraseña incorrecta" con "Volver a escribirla".
65. Como usuario con un certificado vencido o revocado, quiero ver por qué no puedo firmar con "Elegir otro certificado".
66. Como usuario que abre un PDF con contraseña de apertura, quiero un aviso "PDF protegido" con "Escribir contraseña del PDF".
67. Como usuario que abre un PDF dañado, quiero "PDF dañado" con "Elegir otro PDF".
68. Como usuario sin permiso en la carpeta de destino, quiero "Sin permiso para guardar" con "Elegir carpeta".
69. Como usuario que verifica sin conexión, quiero un aviso "No comprobada" con "Comprobar de nuevo".
70. Como usuario, quiero que los avisos se distingan de los errores por el color y el icono, no solo por el color.

## Implementation Decisions

### Arranque y ventana

- El splash deja de ser una ventana aparte: es una capa dentro de la ventana principal, que arranca maximizada. Mientras la app se inicializa, la capa tapa el contenido; después se funde con él. Así no hay salto entre ventanas y desaparece el fotograma negro, porque la ventana solo se muestra después de pintar su primer contenido.
- El splash ya existente (ventana propia de 520×320 con bloque de marca, versión y barra de progreso) y el cambio sin commit en el arranque (mínimo de 2 s y maximizar) se sustituyen por este diseño. Se conservan su flujo de errores dentro del splash, sin ventana emergente, y el respeto a "Efectos de animación".
- Contenido de la capa:
  - Arriba: el símbolo de FIRMATH, a unos 64 px.
  - Debajo: la palabra FIRMATH en la tipografía de marca. Los dos centrados.
  - Abajo, discreta: la imagen "Desarrollado por ATHENDAT", que es un PNG blanco sobre transparente. Se usa como máscara y se tiñe con el color de texto del tema efectivo.
  - Tiempo: mínimo 2 s. Si la inicialización pasa de 3 s, aparece un indicador de progreso pequeño.
- El splash usa el material del tema activo: Mica (sin tinte en Como Windows, teñido de papel en Papel y Papel nocturno) y su respaldo en Windows 10.
- **Estado de la ventana:** forma parte de los ajustes del usuario, con este formato: maximizada, o tamaño y posición en píxeles independientes del DPI. Sin estado guardado, la ventana abre maximizada. Si el rectángulo guardado ya no cae en ningún monitor visible, abre maximizada en el monitor principal. "Pantalla completa" significa maximizada, no el modo F11.

### Tema Como Windows

- El valor del tema que hoy es "Del sistema" pasa a llamarse Como Windows en el dominio, los textos y los ajustes, y sigue siendo el valor por defecto. Los ajustes guardados con el valor antiguo se leen como Como Windows, sin migración visible para el usuario.
- **Paleta propia.** Como Windows tiene su propio juego de recursos, junto a Papel y Papel nocturno. Sus claves son las mismas que las de Papel y apuntan a los recursos de Windows: rellenos de superficie y de tarjeta, colores de texto, trazos y acento del sistema. Así las pantallas no se escriben dos veces, solo cambia el diccionario.
- **Acento.** Hoy la app redefine las claves de acento del sistema con la tinta de FIRMATH, y eso tiene que quedar limitado a Papel y Papel nocturno. En Como Windows el acento es el del usuario y se actualiza en caliente.
- **Clave de marca.** El azul tinta de la marca (manifiesto, tinta de la apariencia en las vistas previas) tiene su propia clave, que nunca depende del acento.
- **Tipografía.** La tipografía de FIRMATH (Fraunces en títulos y palabra FIRMATH, Segoe UI Variable en el resto) es común a los tres temas.
- **Materiales en Como Windows.**
  - Mica base sin tinte en la ventana, con la barra de título y la barra lateral transparentes sobre ella.
  - Relleno de tarjeta del sistema en las tarjetas.
  - Acrylic en las superficies flotantes, que es el comportamiento por defecto de WinUI.
  - Sin Mica Alt.
  - En Windows 10, fondo sólido base del sistema.
- **Materiales en Papel y Papel nocturno.** Conservan el Mica teñido de papel actual sin cambios.
- **Selector de tema.** En Ajustes, el control segmentado sustituye a los tres botones de opción, con la misma lógica de guardado inmediato.

### Barra lateral y navegación

- La ventana principal usa un panel de navegación lateral nativo de WinUI, a la izquierda, debajo de la barra de título propia de 36 px que ya existe.
  - Cuatro elementos con icono: Firmar, Verificar, Mis certificados y Ajustes.
  - Al pie, la tarjeta del certificado predeterminado, que sustituye a la píldora de la Mesa y reutiliza su lógica de "vence pronto".
  - En ventanas estrechas pasa a modo compacto, solo con iconos.
- La navegación de Presentation distingue los **destinos de primer nivel** (Mesa, Verificar, Mis certificados, Ajustes) de las demás pantallas.
  - Elegir un destino de primer nivel reemplaza la pila por ese destino.
  - El estado de navegación expone si la barra lateral debe verse: visible solo cuando la pantalla visible es un destino de primer nivel, y oculta en Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar y Firmado.
  - También expone cuál es el destino actual, para marcarlo en la barra.
- Las pantallas de flujo mantienen su "Atrás" y "Cancelar" actuales. Desaparecen "Volver a la Mesa" en Ajustes, Verificar y Mis certificados, y la píldora y el engranaje de la Mesa.
- La historia 17 del spec de la fase 1 queda sustituida en Windows por el ADR 0004.

### Mesa, Ajustes y estados de error

- **MesaViewModel** expone:
  - La línea de paso, "Paso 1 de 3 · Abre el PDF".
  - Si hay recientes, para decidir la altura de la zona: 280 o 420 px.
  - El texto de la Mesa sin recientes.
  - Para cada reciente: nombre, dónde quedó la firma ("Página N" o "Sin firma visible") y cuándo, en hora local, con el formato relativo que ya usa la app.
- La vista de la Mesa quita la tarjeta envolvente y pone el enlace a Verificar junto al título.
- **Ajustes** reorganiza su vista según el diseño, sin añadir ni quitar opciones, y añade el pie con "Editar mi firma" y la versión.
  - No se añade el interruptor "Firmar desde el Explorador": la app ya registra la entrada del menú contextual al instalarse.
- **Errores** siguen como InfoBar del sistema, con la severidad actual: aviso para "PDF protegido" y "No comprobada", error para el resto.
  - Cada estado de error define título, frase y texto del botón de salida, con los textos de la hoja "Estados de error".
  - El botón ejecuta la acción de salida correspondiente: volver a escribir la contraseña, elegir otro certificado, escribir la contraseña del PDF, elegir otro PDF, elegir carpeta o comprobar de nuevo.

## Testing Decisions

- **Qué es una buena prueba.** Se prueba el comportamiento que el usuario ve, a través de las interfaces públicas de los ViewModels y de la navegación, nunca la estructura interna del XAML ni detalles de implementación. Lo visual sin costura automática (Mica, Acrylic, acento, splash, fundidos) se verifica a mano abriendo la app empaquetada, en los tres temas y, si es posible, en Windows 10.
- **Costura principal: Presentation**, con la navegación simulada y los ViewModels. Se prueba:
  - Que elegir un destino de primer nivel reemplaza la pila.
  - Que la barra lateral es visible solo en destinos de primer nivel y oculta en la configuración inicial y el flujo de firma, incluido el arranque con un PDF desde el Explorador.
  - Que el destino actual se marca, y que "Firmar otro" vuelve a la Mesa con la barra.
  - Que el tema por defecto es Como Windows y que un valor guardado antiguo se lee como Como Windows.
  - El estado de la ventana: maximizada sin estado previo, restaurada con estado y maximizada si el rectángulo cae fuera de los monitores.
  - En la Mesa: línea de paso, altura según recientes y datos de cada fila reciente.
  - En la tarjeta del certificado: titular, vigencia, vence pronto y estado sin certificado.
  - En los estados de error: título, frase y acción de salida de cada uno.
- **Prior art:**
  - Navegación: las pruebas actuales de navegación con la navegación simulada.
  - Ajustes: las de AjustesViewModel.
  - Mesa: las de MesaViewModel y recientes.
  - Certificado en la Mesa: las de "mi certificado en la Mesa".
  - Errores: las de estados de error.
- **Costura secundaria: Windows.Common**, con la prueba estática de recursos XAML. Se amplía para exigir:
  - Que el diccionario de Como Windows define las mismas claves con los mismos tipos que Papel y Papel nocturno.
  - Que todo recurso propio usado en el XAML existe.
  - Que la clave de marca no depende del acento.
- **La prueba existente que prohíbe las ventanas emergentes de error** sigue aplicando al splash.

## Out of Scope

- La app MAUI (Android): etapa 2.
- El interruptor "Firmar desde el Explorador" en Ajustes.
- Cambios en las pantallas del flujo de firma (Importar certificado, Crear mi firma, Colocar, Confirmar, Firmado, Verificar, Mis certificados) más allá de quitar "Volver a la Mesa" y de que se oculte o muestre la barra lateral.
- Nuevos ajustes, cambios en el motor PDF, en la firma o en la verificación.
- El modo F11 (pantalla completa sin barra de tareas).
- Publicar un nuevo release o MSIX firmado.

## Further Notes

- **Diseño de referencia:** el lienzo "FIRMATH — Pantallas" (11 pantallas), también exportado como HTML. Su hoja "Estados de error" es la fuente de los textos de error.
- **Glosario:** se añadieron los términos de la sección Interfaz: Tema, Papel, Papel nocturno y Como Windows. "Apariencia" sigue reservada a cómo se ve una firma.
- **ADR 0004:** recoge la barra lateral, que sustituye a la historia 17 de la fase 1 en Windows.
- **Orden de trabajo acordado:**
  1. Splash y ventana maximizada que recuerda su estado.
  2. Tema Como Windows.
  3. Barra lateral y navegación.
  4. Retoques de Mesa, Ajustes y estados de error.
- **Verificación manual:** para comprobar el splash hay que desplegar con una disposición que incluya los recursos de la app (la ejecución desde Visual Studio o el MSIX de `Publicar-FIRMATH.ps1`). Registrar a mano la salida de `dotnet build` deja fuera la carpeta de recursos y el logo no aparece.
- **Pendiente para la etapa 2 (MAUI/Android):** `MesaViewModel` lleva medidas de diseño de Windows (`AltoDeFila = 56` y `AltoDeLaZona`: 280 con recientes, 420 sin ellos), y Android comparte ese ViewModel aunque no las usa. En la etapa 2 hay que pasarlas al XAML de WinUI como recursos (`alto-fila-reciente`, `alto-zona-con-recientes`, `alto-zona-sin-recientes`), elegidas según `HayRecientes`. El ViewModel queda solo con el estado, y las pruebas de `RecientesTests` comprueban el estado en vez de los píxeles. Lo señaló la revisión de código final de la etapa 1.
- **Decisiones pendientes para la etapa 2**, abiertas tras la revisión de código final de la etapa 1:
  1. **Pie de Ajustes:** ¿lleva también el crédito "Desarrollado por Athendat", con el isotipo y el enlace a athendat.cu como en la Bienvenida, y queda "FIRMATH {versión}" solo para la versión? Hoy dice "FIRMATH {versión} de ATHENDAT · firmath.cu".
  2. **Nombres del tema en el código:** ¿se renombran `Tema.Claro`/`Tema.Oscuro`, `EsClaro`, `ElegirClaroCommand` y las etiquetas "Claro"/"Oscuro" de `AjustesPage` a Papel y Papel nocturno, como pide el glosario? Si Android sigue con "Del sistema", hay que anotar la excepción en el glosario o en una ADR.
  3. **Enlace "Volver":** sigue en Verificar y Mis certificados cuando la barra lateral está oculta (por ejemplo, "Ver firmas" desde Colocar). El spec no lo recoge. ¿Se queda como desviación acordada?
  4. **Error del splash a los 30 s:** `SplashDeArranque.Limite` con "FIRMATH está tardando demasiado en iniciarse…". El spec solo pide el mínimo de 2 s y el indicador a los 3 s. ¿Se queda?
  5. **Iconos de "Qué necesitas" en la Bienvenida:** usan `tinta`, que en Como Windows es el acento del usuario. ¿Deben usar `tinta-marca`? Depende de qué abarque "manifiesto" en el diseño.
  6. **Tabla de estados de error:** vive en `ConfirmarViewModel` (`Describir`, `TextoDeSalida`) y la usan Importar, Mesa y Verificar. ¿Se saca a un tipo propio?
  - Además, en Importar se lee "oelige el archivo", sin espacio. Ya pasaba antes del rediseño; e785948 solo lo arregló en la Mesa.
