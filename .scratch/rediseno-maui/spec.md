# Rediseño de las pantallas de Android (MAUI), etapa 2

Status: ready-for-agent

## Problem Statement

Quien usa FIRMATH en Android navega como en la fase 1. La Mesa es la única pantalla principal, y a Verificar, Mis certificados y Ajustes se llega con un engranaje, una píldora o un enlace escondido al final de la Mesa. Cada una de esas pantallas tiene su propio botón Atrás, y para pasar de Ajustes a Verificar hay que volver primero a la Mesa. Windows ya cambió a una barra lateral con cuatro secciones, y las dos apps comparten la misma navegación, así que Android se queda atrás.

Además:
- Al abrir la app solo se ve un splash azul sin crédito.
- La Mesa no muestra de un vistazo con qué certificado se va a firmar.
- El pie de Ajustes dice «FIRMATH 1.0» aunque la app sea otra versión.
- En las franjas de error, un aviso y un error solo se distinguen por el color.
- En Colocar y Confirmar sobra «Cancelar», y en un PDF largo no hay forma rápida de ir a la primera o a la última página.

## Solution

FIRMATH en Android pasa a navegar por secciones, con una barra inferior que lleva a Firmar, Verificar, Certificados y Ajustes. En tablet o con el teléfono en horizontal, la barra se convierte en un riel lateral. La barra desaparece mientras se configura la app, mientras se firma y mientras el teclado está abierto. La Mesa se renueva: arriba, la tarjeta del certificado predeterminado; debajo, la zona para abrir el PDF y los firmados recientes. Al arrancar aparece una pantalla propia con el crédito de ATHENDAT.

Todas las demás pantallas se quedan como están hoy, con unos pocos ajustes:
- Colocar y Confirmar pierden «Cancelar».
- Colocar gana los botones de primera y última página.
- Las secciones pierden su botón Atrás.
- La etapa de la configuración inicial pasa a la cabecera.
- Los chips de Crear mi firma pierden la casilla.

En las dos apps:
- El pie de Ajustes muestra la versión real y el crédito de Athendat.
- Las franjas de error llevan icono.
- El tercer tema conserva lo que cada usuario eligió, ahora bien nombrado.

## User Stories

### Navegación

1. Como usuario de Android, quiero una barra inferior con Firmar, Verificar, Certificados y Ajustes, para llegar a cualquier sección con un toque.
2. Como usuario, quiero que el icono de la sección en la que estoy se vea relleno sobre una píldora y con el texto en negrita, para saber siempre dónde estoy.
3. Como usuario con el tema claro, quiero que ese icono relleno se pinte en tinta, el azul de FIRMATH, para que contraste con el fondo claro.
4. Como usuario con el tema oscuro, quiero que ese icono relleno se pinte en papel, para que contraste con el fondo oscuro.
5. Como usuario, quiero que la app abra en Firmar, para empezar por lo que más hago.
6. Como usuario, quiero que cambiar de sección no acumule pantallas detrás, para que Atrás no me lleve por un camino extraño.
7. Como usuario, quiero que el botón Atrás del sistema me lleve a Firmar desde Verificar, Certificados o Ajustes, para volver siempre al mismo sitio.
8. Como usuario en Firmar, quiero que Atrás cierre la app, como en las demás apps de Android.
9. Como usuario que configura la app por primera vez, quiero que no se vea la barra, para concentrarme en terminar la configuración.
10. Como usuario que está firmando, quiero que no se vea la barra en Colocar, Confirmar y Firmado, para no salirme del flujo por error.
11. Como usuario que comparte un PDF con FIRMATH desde otra app, quiero ir directo al flujo de firma sin barra, para firmar enseguida.
12. Como usuario que acaba de firmar, quiero que «Firmar otro» me devuelva a la Mesa con la barra, para seguir con otro documento.
13. Como usuario que escribe en un campo, quiero que la barra se oculte mientras el teclado está abierto, para tener más espacio.
14. Como usuario que cierra el teclado, quiero que la barra vuelva, para seguir navegando.
15. Como usuario de tablet o con el teléfono en horizontal, quiero las cuatro secciones en un riel a la izquierda, para aprovechar el ancho de la pantalla.
16. Como usuario que gira el teléfono, quiero que la barra y el riel se intercambien en el momento, sin reiniciar la pantalla.
17. Como usuario de TalkBack, quiero que la barra se anuncie como navegación de secciones, con el nombre de cada una y cuál está elegida, para orientarme sin verla.
18. Como usuario con dedos grandes, quiero que cada elemento de la barra se pueda tocar con holgura, para no equivocarme de sección.
19. Como usuario, quiero que Verificar, Mis certificados y Ajustes no tengan botón Atrás propio, porque la barra y el Atrás del sistema ya cumplen esa función.

### Mesa

20. Como usuario, quiero ver arriba de la Mesa una tarjeta con el titular de mi certificado predeterminado y hasta cuándo es vigente, para saber con qué voy a firmar.
21. Como usuario, quiero que tocar esa tarjeta me lleve a Mis certificados, para cambiar de certificado o revisarlo.
22. Como usuario con un certificado que vence pronto, quiero que la tarjeta lo avise con borde ámbar, icono de aviso y los días que quedan, para renovarlo a tiempo.
23. Como usuario sin certificado predeterminado, quiero que la tarjeta me invite a importar uno y me lleve a importarlo, para poder firmar.
24. Como usuario, quiero ver «Firmar un documento» y «Paso 1 de 3 · Abre el PDF», para saber en qué punto del proceso estoy.
25. Como usuario que recibió un PDF firmado, quiero un enlace a Verificar junto al título, para comprobarlo sin buscar.
26. Como usuario, quiero un botón «Abrir PDF» bien visible, para empezar a firmar con un toque.
27. Como usuario, quiero que la Mesa me recuerde que también puedo compartir un PDF desde cualquier app hacia FIRMATH, para usar el camino más cómodo.
28. Como usuario con documentos firmados hace poco, quiero ver la lista debajo de una zona de apertura más baja, para encontrarlos sin desplazarme.
29. Como usuario, quiero que cada firmado reciente muestre su nombre, dónde quedó la firma («Página N» o «Sin firma visible») y cuándo, para reconocerlo.
30. Como usuario, quiero que tocar un firmado reciente lo abra en Verificar, para revisar su firma.
31. Como usuario sin firmados recientes, quiero una zona de apertura más alta y un texto que explique que aquí veré lo que firme y que el original nunca se toca, para entender qué esperar.
32. Como usuario, quiero que la Mesa ya no tenga engranaje, píldora ni enlace al pie, porque la barra y la tarjeta los sustituyen.
33. Como usuario con Papel nocturno, quiero la Mesa con sus colores nocturnos, para firmar de noche cómodamente.
34. Como usuario, quiero que los botones de la Mesa tengan el mismo estilo que el resto de FIRMATH, para que la app se sienta una sola.

### Arranque

35. Como usuario de Android 12 o posterior, quiero que el splash del sistema muestre el icono de FIRMATH sobre fondo papel, para que el arranque se vea coherente con la app.
36. Como usuario de Android 12 o posterior, quiero ver en ese mismo splash, abajo y discreto, «Desarrollado por ATHENDAT», para saber quién hace la app sin que distraiga.
37. Como usuario con el teléfono en modo noche, quiero que el splash salga en papel nocturno, para que no me deslumbre.
38. Como usuario, quiero que el splash dure al menos 2 segundos, para que no parpadee.
39. Como usuario, quiero que, si la app no puede arrancar, el error se vea en la propia app y nunca en un diálogo, para saber qué pasa.
40. Como usuario que abre la app con un PDF compartido, quiero pasar por el splash y luego directo al flujo de firma, para firmar enseguida.
41. (Retirada el 2026-11-27: indicador a los 3 s. El splash del sistema no admite controles.)
42. (Retirada el 2026-11-27: pantalla propia en el tema elegido y fundido propio. Se usa solo el splash del sistema.)
43. (Retirada el 2026-11-27: error a los 30 s en la pantalla de arranque.)

### Pantallas que se conservan

44. Como usuario que ya conoce la app, quiero que Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar, Firmado, Verificar, Mis certificados y Ajustes se vean igual que hoy, para no tener que volver a aprenderlas.
45. Como usuario nuevo, quiero que la Bienvenida siga sin la etiqueta «Bienvenida» ni el crédito, para que sea limpia.
46. Como usuario en la configuración inicial, quiero ver la etapa («Configuración inicial · 1 de 2») junto al botón Atrás, para saber cuánto me falta.
47. Como usuario que crea su firma, quiero que los chips de «Acompaña tu firma con» se marquen tocándolos, con relleno y borde de tinta y sin casilla, para que se vean más limpios.
48. Como usuario de TalkBack, quiero que cada chip se anuncie como casilla marcada o no marcada, para saber qué acompaña mi firma.
49. Como usuario en Colocar o Confirmar, quiero que no esté «Cancelar», porque Atrás ya me deja salir.
50. Como usuario que coloca su firma en un PDF largo, quiero botones para ir a la primera y a la última página, para no pasar página por página.
51. Como usuario en la primera o la última página, quiero que el botón correspondiente esté desactivado, para no pulsar algo que no hace nada.
52. Como usuario de TalkBack, quiero que esos botones digan «Primera página» y «Última página», para saber qué hacen.
53. Como usuario, quiero que en Ajustes el tema se elija entre «Claro», «Oscuro» y «Del sistema», como hoy.
54. Como usuario, quiero que Ajustes conserve «Acerca de», con la licencia y los enlaces, para consultar el código y los textos legales.

### Pie de Ajustes, en las dos apps

55. Como usuario, quiero ver al pie de Ajustes «FIRMATH», la versión real de la app y «desarrollada por Athendat», para saber qué versión tengo y quién la hace.
56. Como usuario, quiero que «Athendat» vaya con su isotipo y abra athendat.cu, para conocer a quien desarrolla la app.
57. Como usuario de Android, quiero que la versión del pie sea la de la app instalada y no un «1.0» fijo, para dar el dato correcto al pedir ayuda.
58. Como usuario, quiero que «Editar mi firma» siga en el pie, encima de esa línea, como hoy.

### Errores, en las dos apps

59. Como usuario, quiero que cada franja de error lleve un icono, ✕ en un círculo para los errores y ⚠ en un triángulo para los avisos, para distinguirlos aunque no distinga bien los colores.
60. Como usuario, quiero que las franjas sigan dentro de la pantalla, con título, frase y botón de salida, nunca en un diálogo ni en un aviso que desaparece solo, para leerlas con calma.
61. Como usuario que escribe mal la contraseña, quiero que el aviso siga debajo del campo, como hoy, para corregirla donde estoy.
62. Como usuario de TalkBack, quiero que el icono no se lea como texto, porque el título ya dice si es un aviso o un error.

### Tema, en las dos apps

63. Como usuario de Windows que tenía «Como Windows», quiero seguir en él tras actualizar, para no perder mi elección.
64. Como usuario de Android que tenía «Del sistema», quiero seguir en él tras actualizar, para no perder mi elección.
65. Como usuario nuevo, quiero que el tema por defecto siga siendo el claro, como hoy.
66. Como usuario de Windows con «Como Windows», quiero que los iconos de «Qué necesitas» en la Bienvenida sigan en el azul de FIRMATH y no en mi color de acento, porque son parte de la marca.

## Implementation Decisions

### Regla de las pantallas que se conservan

- Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar, Firmado, Verificar, Mis certificados y Ajustes no se rediseñan. Se conservan sus estilos, colores, tamaños, espaciados, textos y estructura.
- Solo se aplican los ajustes que recogen las historias 45–54, 55–58 y 59–62.
- La revisión de cada ticket rechaza cualquier otro cambio en esas pantallas.
- Lo nuevo de verdad es la Mesa, la barra o el riel y el splash con el crédito de ATHENDAT.

### Navegación (Presentation, compartida por las dos apps)

- La propiedad del servicio de navegación que dice si se ve la barra lateral pasa a tener un nombre neutral, **navegación principal visible**, porque ahora la usan la barra lateral de Windows y la barra inferior de Android. La regla no cambia: es visible solo en una sección (Mesa, Verificar, Mis certificados o Ajustes).
- La sección actual sigue expuesta para marcarla.
- La pila con secciones sigue siendo la Mesa sola, o la Mesa con una sección encima. Por eso Atrás desde una sección vuelve a la Mesa, y Atrás en la Mesa sale de la app.

### Barra inferior y riel (MAUI)

- Es un control propio de la app, enlazado al estado de navegación. No se usan las pestañas del Shell, porque la pila la gestiona la navegación de Presentation. Se muestra en las cuatro secciones.
- Medidas:
  - la barra mide 80 dp, sobre papel-hoja, con una línea superior en pliegue;
  - cada elemento tiene un icono de 24 dp y un texto de 12 dp («Firmar», «Verificar», «Certificados», «Ajustes»);
  - la zona táctil de cada elemento es de al menos 48 dp.
- El elemento elegido lleva:
  - una píldora de 56×32 en tinta lavada;
  - el icono relleno, en tinta sobre el tema claro y en papel sobre el oscuro, con los detalles interiores en el color contrario;
  - el texto en negrita y en tinta.
  Los iconos y sus versiones rellenas son los del lienzo, dibujados como vectores.
- A partir de 600 dp de ancho, el mismo control se dibuja como riel vertical de 88 dp a la izquierda, con los elementos apilados. Cambia en caliente al girar.
- Con el teclado del sistema abierto, la barra o el riel se oculta en cualquier sección, y vuelve al cerrarlo.
- La descripción del Shell deja de decir que la app no tiene pestañas ni menú, y cita la ADR 0005.

### Mesa (MAUI, con datos de Presentation)

- La vista se rehace según el lienzo (A6, A6b y A6c), de arriba abajo:
  - la tarjeta del certificado predeterminado, que reutiliza la lógica actual del certificado en la Mesa, con tres estados: vigente, vence pronto y sin certificado;
  - el título, la línea de paso y el enlace a Verificar;
  - la zona de apertura, con el botón «Abrir PDF» y la pista de compartir;
  - la lista de recientes.
- Desaparecen el engranaje, la píldora y el enlace del pie.
- Los botones usan el estilo de botón de FIRMATH: radio 6, 52 dp de alto y negrita.
- **Medidas fuera del ViewModel:** el ViewModel de la Mesa deja de exponer alturas de diseño y se queda con el estado (si hay recientes y los datos de cada uno). Cada app define sus alturas en su propio XAML:
  - Windows: fila de 56, zona de 280 con recientes y de 420 sin ellos. Se ve igual que hoy.
  - Android: fila de 56, zona de 184 con recientes y de 300 sin ellos.

### Arranque (MAUI): solo el splash del sistema (decisión del 2026-11-27)

- No hay pantalla de arranque propia. El splash del sistema pasa del azul tinta al color papel, con el símbolo de FIRMATH en tinta, y en modo noche usa papel nocturno.
- En Android 12 o posterior, el splash lleva abajo la imagen de marca «Desarrollado por ATHENDAT» (`android:windowSplashScreenBrandingImage`), en un tema propio que hereda de `Maui.SplashTheme` y está declarado en `values-v31`. No hace falta `values-night-v31`: la imagen y su color ya cambian solos con el modo noche. En versiones anteriores no hay imagen de marca.
- El mínimo de 2 s se consigue con la biblioteca AndroidX SplashScreen (`InstallSplashScreen` y `SetKeepOnScreenCondition`), y el tiempo sale del modelo de arranque de Presentation.
- El splash sigue el modo noche del teléfono, no el tema elegido en Ajustes. No hay indicador a los 3 s ni error a los 30 s en el splash. Si el arranque falla, el error se muestra dentro de la app, nunca en un diálogo. El fundido de salida es el del sistema.

### Barras del sistema y oscurecido forzado (MAUI, decisión del usuario del 2026-11-27)

- La barra de estado, la de navegación y el fondo de la ventana se pintan del color papel del tema de FIRMATH, con iconos oscuros en Papel y claros en Papel nocturno. Se repintan al aplicar el tema y cuando la app vuelve al frente. Si no, Android usa un color fijo que no sigue el tema elegido.
- El tema de la app desactiva el oscurecido forzado (`forceDarkAllowed=false`), para que el modo oscuro de MIUI no invierta Papel.
- Entre secciones se cambia de página sin animación; al entrar en un flujo o salir de él se mantiene el fundido de Shell.

### Tema (Presentation, compartida)

- El tercer valor del tema pasa de «ComoWindows» a «DelSistema». Claro y Oscuro no cambian, y tampoco las etiquetas visibles: «Como Windows» en Windows y «Del sistema» en Android.
- Las propiedades y comandos del ViewModel de Ajustes que llevan ese nombre se renombran igual.
- El archivo de ajustes lee «ComoWindows» y «DelSistema» como el tercer tema, y escribe «DelSistema».
- Los valores por defecto no cambian: tema claro, recordar colocación activado, comprobar en línea desactivado y sello de tiempo activado.

### Pie de Ajustes y versión (las dos apps)

- Hay un solo texto del pie, común a las dos apps, formado con el servicio de versión del producto. Desaparecen el texto actual de Windows («… de ATHENDAT · firmath.cu») y los textos móviles con la versión fija.
- El enlace a Athendat reutiliza el nombre, la dirección y el texto de ayuda de la Bienvenida.
- El isotipo es el vector de la Bienvenida de Windows, con su color de marca. Android incorpora ese color a sus dos paletas.

### Errores (las dos apps)

- En Android, la franja de error pasa a ser un componente compartido que dibuja el icono según la gravedad: ✕ en lacre para los errores y ⚠ en ámbar para los avisos. Conserva el borde, el radio, el relleno, el título, la frase y el botón de salida actuales.
- La usan todas las franjas de Android.
- El aviso de contraseña incorrecta bajo el campo se queda como está, sin franja.
- Windows no cambia, porque sus franjas nativas ya llevan icono.

### Bienvenida de Windows

- Los iconos de «Qué necesitas» pasan del color tinta, que en «Como Windows» es el acento del usuario, al color de marca fijo.

## Testing Decisions

- **Qué es una buena prueba:** comprueba lo que el usuario ve y hace a través de los ViewModels y la navegación de Presentation, con los dobles existentes. Nunca la estructura del XAML ni detalles internos.
- **Costura única: Presentation.** Se prueban:
  - que la navegación principal es visible solo en las secciones, incluido el arranque con un PDF compartido;
  - la sección actual;
  - Atrás desde una sección;
  - que «Firmar otro» vuelve a la Mesa con la barra;
  - la lectura de «ComoWindows», «DelSistema», «Claro» y «Oscuro», y la escritura de «DelSistema»;
  - que el pie lleva la versión real;
  - el mínimo del arranque;
  - los estados de la tarjeta del certificado;
  - los datos de los recientes por estado, sin píxeles;
  - los comandos de primera y última página en Colocar y cuándo se pueden usar.
- **Prior art:** las pruebas actuales de navegación con la navegación simulada, las de los ViewModels de Ajustes, Mesa y Colocar, las de recientes, las del certificado en la Mesa y las del modelo de arranque.
- **Sin costuras nuevas.** La prueba estática de recursos XAML de Windows solo se amplía con las alturas de la Mesa. Sigue aplicando la prueba que prohíbe los errores en ventanas emergentes.
- **Lo visual de Android se comprueba a mano**, en un emulador o un teléfono, con la app a la vista:
  - la barra en las cuatro secciones;
  - su ausencia en el flujo de firma y en la configuración inicial;
  - Atrás del sistema;
  - el teclado;
  - el riel en horizontal;
  - los dos temas;
  - el arranque;
  - capturas de antes y después de cada pantalla conservada.

## Out of Scope

- Rediseñar cualquier pantalla conservada más allá de los ajustes listados.
- Un tema nativo de Android con colores dinámicos.
- iOS.
- Nuevos ajustes, cambios en la firma, en la verificación o en el motor PDF.
- Sacar la tabla de estados de error del ViewModel de Confirmar.
- Quitar el límite de 30 s del arranque de Windows.
- Quitar «Volver» en Verificar y Mis certificados de Windows cuando se llega desde un flujo.
- Publicar un release o un APK firmado.

## Further Notes

- **Diseño de referencia:** las filas «Android · …» del lienzo «FIRMATH — Pantallas» (https://claude.ai/artifact/Vvkowhq6tFrJzN9916CvyG), pantallas A2 a A13. A13 resume las franjas de error con su icono.
- **ADR 0005:** barra inferior en Android, con el teclado y el icono relleno. La ADR 0004 cubre Windows.
- **Glosario:** se añaden Del sistema, Sección y Mesa. Papel y Papel nocturno se muestran como «Claro» y «Oscuro».
- **Historia de las decisiones:** el archivo de preparación de esta etapa, junto a este spec.
