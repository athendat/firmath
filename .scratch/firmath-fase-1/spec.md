# FIRMATH, fase 1: firmar y verificar PDF en WinUI 3 y Android

Status: ready-for-agent

## Problem Statement

En Cuba, quien tiene un certificado digital de Softel, Tecnomática, Segurmática, XETID o DATYS no tiene una forma sencilla, confiable y sin conexión de firmar un PDF con validez legal, ni de comprobar las firmas de los PDF que recibe.

Las herramientas que existen tienen varios problemas:

- Muchas envían el documento a un servidor.
- Otras pegan una imagen que parece una firma pero no lo es.
- Las demás hablan un lenguaje técnico (hash, PKCS, llave privada) que el usuario no entiende.

La demo de ComiteCelimar demostró que el proceso funciona, pero depende de iText (AGPL), solo existe en WPF y mezcla las reglas del producto con la biblioteca PDF. Además deja pasar casos peligrosos:

- Firma con SHA-256 aunque la clave sea P-384.
- Un `/DSS` en el PDF tapa los cambios posteriores a la firma.
- Acepta certificados que no permiten firmar documentos.
- Confía en todo el almacén de Windows.

## Solution

FIRMATH es una app para Windows (WinUI 3) y Android (.NET MAUI) que firma un PDF en tres pasos: abrir, colocar y firmar.

- **Firmar:** el usuario coloca su apariencia en la página, o elige una firma invisible. Escribe la contraseña de su certificado y obtiene un firmado nuevo. El original nunca se toca. Todo pasa en el equipo y sin conexión.
- **Verificar:** muestra, para cada firma de un PDF recibido, uno de cuatro estados (Válida, No comprobada, Documento modificado o No válida) en español llano. Los detalles técnicos se reservan para una sección plegable.
- **Mis certificados:** guarda los certificados recordados cifrados en el equipo. La contraseña nunca se guarda.
- **Diseño:** los tres artefactos aprobados son la fuente de verdad para el flujo, los textos, los estados y el estilo.
  - En Android se usa tal cual el sistema de diseño FIRMATH.
  - En Windows, ese sistema se combina con Fluent de Windows 11.

## User Stories

### Primera vez

1. Como usuario nuevo, quiero ver una Bienvenida que explique en una frase qué hace FIRMATH y qué necesito, para saber si puedo usarla antes de empezar.
2. Como usuario nuevo, quiero que la Bienvenida solo aparezca si no tengo ningún certificado recordado ni ninguna apariencia guardada, para no repetir la configuración.
3. Como usuario nuevo, quiero ver "Configuración inicial · 1 de 2" y "2 de 2", para saber cuánto me falta.
4. Como usuario, quiero importar mi certificado .p12 o .pfx eligiendo el archivo, o arrastrándolo en Windows, para empezar a firmar.
5. Como usuario de Android, quiero abrir un .p12 o .pfx desde el correo o WhatsApp con Compartir → FIRMATH, para no tener que buscarlo en Archivos.
6. Como usuario, quiero escribir la contraseña del certificado y ver "Esa contraseña no abre el certificado. Prueba otra vez." si me equivoco, para corregirla sin perder lo que hice.
7. Como usuario, quiero ver el titular, quién lo emitió, el tipo (persona natural o jurídica) y la fecha de validez cuando el certificado se abre, para confirmar que es el correcto.
8. Como usuario, quiero que FIRMATH rechace un certificado que no permite firmar documentos, para no obtener firmas que luego salgan No válidas.
9. Como usuario, quiero decidir si recuerdo el certificado en este equipo (activado por defecto), sabiendo que se guarda cifrado y que la contraseña nunca se guarda, para elegir entre comodidad y privacidad.
10. Como usuario, quiero crear mi apariencia dibujando con el dedo, el ratón o el lápiz, para que se parezca a mi firma en papel.
11. Como usuario, quiero crear mi apariencia escribiendo mi nombre y eligiendo un estilo de letra manuscrita (Caveat, Nothing You Could Do o Reenie Beanie), para no tener que dibujar.
12. Como usuario, quiero crear mi apariencia desde una foto o un escaneo de mi firma, para usar la que ya tengo en papel.
13. Como usuario, quiero que al elegir una imagen se me recuerde "Una imagen no es una firma digital. FIRMATH siempre añade la firma con tu certificado.", para no confundir apariencia con firma.
14. Como usuario, quiero acompañar mi apariencia con nombre, fecha y hora, lugar, motivo o logo, para que quien vea el PDF tenga contexto.
15. Como usuario, quiero ver una vista previa de cómo quedará la apariencia en la página, para ajustarla antes de guardar.
16. Como usuario, quiero borrar el trazo y repetirlo cuantas veces quiera, para quedar conforme.

### Mesa

17. Como usuario, quiero que la Mesa sea la pantalla principal y esté dedicada a firmar, sin pestañas ni menú lateral, para ir directo a lo que vengo a hacer.
18. Como usuario de Windows, quiero arrastrar un PDF a la Mesa ("Arrastra aquí el PDF que quieres firmar") o elegirlo, para abrirlo rápido.
19. Como usuario de Windows, quiero hacer clic derecho en un PDF del Explorador y elegir "Firmar con FIRMATH", siempre disponible, para abrirlo directamente en Colocar.
20. Como usuario de Android, quiero pulsar "Abrir PDF" o compartir un PDF desde cualquier app a FIRMATH, para empezar a firmar.
21. Como usuario, quiero ver en la cabecera una etiqueta con mi certificado y su estado, para saber con qué voy a firmar.
22. Como usuario, quiero que esa etiqueta se vuelva ámbar y que la Mesa me avise cuando falten 30 días o menos para que venza mi certificado, para renovarlo a tiempo.
23. Como usuario con varios certificados recordados, quiero que el aviso diga de quién es el certificado que vence ("Tu certificado de {titular} vence el {fecha}."), para saber cuál renovar.
24. Como usuario, quiero tocar la etiqueta del certificado para abrir Mis certificados, para gestionarlos.
25. Como usuario, quiero tocar el engranaje para abrir Ajustes.
26. Como usuario, quiero ver "Firmados hace poco" con mis últimos 10 firmados, la página o "Sin firma visible", y la fecha, para encontrarlos fácilmente.
27. Como usuario, quiero tocar un firmado reciente para ver sus firmas en Verificar.
28. Como usuario, quiero que un reciente cuyo archivo ya no existe desaparezca de la lista y que Verificar me diga "Ya no encontramos este archivo.", para no quedarme atascado.
29. Como usuario sin recientes, quiero leer "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva.", para entender qué pasará.
30. Como usuario, quiero un enlace "¿Recibiste un PDF firmado? Verifícalo", para comprobar documentos que me envían.

### Abrir un PDF

31. Como usuario, quiero que un PDF con contraseña de apertura me pida esa contraseña ("PDF protegido") y me deje firmarlo, para no tener que quitarle la protección.
32. Como usuario, quiero que un PDF dañado, incluso uno que la biblioteca podría "reparar" en silencio, muestre "PDF dañado" con la salida "Elegir otro PDF", para no firmar un documento corrupto.
33. Como usuario, quiero que un archivo que no es PDF me diga "Conviértelo a PDF y ábrelo aquí", para saber qué hacer.

### Colocar (paso 2)

34. Como usuario, quiero ver "Paso 2 de 3" con la barra de pasos y el nombre del documento, para saber dónde estoy.
35. Como usuario, quiero ver las páginas del PDF con su color real, para elegir dónde firmar.
36. Como usuario de Windows, quiero miniaturas de las páginas para saltar a la que quiero.
37. Como usuario de Android, quiero ampliar con los dedos y tocar donde quiero la firma.
38. Como usuario, quiero hacer clic o tocar donde quiero que aparezca mi apariencia y luego moverla o cambiar su tamaño desde las esquinas, para dejarla en su sitio.
39. Como usuario de Windows, quiero mover la apariencia con las flechas del teclado, para colocarla con precisión y sin ratón.
40. Como usuario, quiero que FIRMATH me impida colocar la apariencia encima de una firma existente ("No se puede colocar encima de una firma existente."), para no estropearla.
41. Como usuario, quiero que, si el PDF ya tiene firmas, Colocar me avise ("Ya tiene 1 firma válida de…") con un enlace "Ver firmas", para saber qué estoy firmando.
42. Como usuario, quiero que, si el documento tiene una firma de certificación que no admite más firmas, Colocar me lo diga ("No admite más firmas": "Quien firmó este documento no permite añadir firmas.") con la salida "Ver firmas" y no me deje continuar, para no invalidar la firma de otro.
43. Como usuario, quiero firmar sin que se vea la firma en la página, sabiendo que la firma con mi certificado se añade igual, para documentos que no necesitan apariencia.
44. Como usuario, quiero cambiar la apariencia desde Colocar ("Cambiar apariencia" en Windows, "Cambiar" en móvil) sin perder el documento.
45. Como usuario, quiero que, con "Recordar dónde coloco la firma" activado, la apariencia aparezca donde la puse la última vez si el PDF tiene el mismo número de páginas y esa página tiene el mismo tamaño, para firmar documentos repetitivos más rápido.
46. Como usuario, quiero que Continuar solo se active cuando haya colocado la apariencia o elegido la firma invisible.
47. Como usuario, quiero Cancelar y volver a la Mesa en cualquier momento.

### Confirmar y firmar (paso 3)

48. Como usuario, quiero ver un resumen (página, sobre qué texto y con qué certificado) con "Cambiar" para cada cosa, porque es el último momento para ajustar algo.
49. Como usuario, quiero elegir otro certificado recordado desde Confirmar.
50. Como usuario, quiero escribir la contraseña del certificado en cada firma, sabiendo que no se guarda.
51. Como usuario, quiero ver y editar el nombre del firmado ("Guardar como"), propuesto con el sufijo de Ajustes (por defecto "_firmado"), y saber dónde se guardará.
52. Como usuario, quiero ver "Firmando…" mientras se firma, para saber que algo está pasando.
53. Como usuario, quiero que una contraseña incorrecta muestre el error junto al campo, sin ventanas emergentes.
54. Como usuario, quiero que un certificado vencido o revocado muestre "Este certificado ya no sirve para firmar. Elige otro o renuévalo con tu autoridad de certificación." con la salida "Elegir otro certificado".
55. Como usuario de Windows, quiero que, si no hay permiso para guardar en la carpeta, se me diga "Sin permiso para guardar" con la salida "Elegir carpeta".
56. Como usuario de Android, quiero que, si no hay espacio, se me diga "Sin espacio en el teléfono" con la salida "Intentar de nuevo".
57. Como usuario, quiero que, si ya existe un archivo con ese nombre, FIRMATH guarde "Contrato_firmado (2).pdf" en vez de sobrescribirlo.
58. Como usuario, quiero que la firma use el algoritmo de hash adecuado a mi clave (SHA-256 para RSA y P-256, SHA-384 para P-384, SHA-512 para P-521), para que la firma sea correcta con certificados de XETID.
59. Como usuario, quiero que, con el sello de tiempo activado y una dirección configurada, mi firma lleve la hora garantizada por un servicio de sellado (B-T).
60. Como usuario, quiero que, si el servicio de sellado no responde, FIRMATH firme igual sin sello y me avise en Firmado ("Firmado sin sello de tiempo: la hora es la de tu equipo."), para que firmar nunca dependa de la red.

### Firmado

61. Como usuario, quiero ver "Firmado." con la animación de la tinta que se seca y el sello (sin animación si el sistema pide reducir movimiento), para tener un cierre claro.
62. Como usuario, quiero leer "Guardamos una copia nueva; tu original sigue igual." y ver el nombre, la carpeta, el titular y la hora del firmado.
63. Como usuario de Windows, quiero "Abrir PDF", "Mostrar en la carpeta" y "Firmar otro".
64. Como usuario de Android, quiero "Compartir", "Abrir PDF" y "Firmar otro".
65. Como usuario, quiero que se me recuerde "Si cambias algo en el PDF firmado, la firma deja de respaldarlo."
66. Como usuario, quiero que "Firmar otro" me devuelva a la Mesa y que Atrás no me lleve de vuelta a Confirmar.

### Verificar

67. Como usuario, quiero abrir cualquier PDF en Verificar y ver un resumen ("3 firmas: 1 válida, 1 no comprobada, 1 con cambios").
68. Como usuario, quiero ver cada firma con su estado (palabra, icono y color), su número ("Firma 2 de 3 · página 4") y una frase llana.
69. Como usuario, quiero que una firma sea **Válida** solo si el documento no cambió, el certificado era válido al firmar, es de una autoridad cubana incluida en FIRMATH y no está revocado.
70. Como usuario, quiero que una firma sea **No comprobada**, nunca Válida, si no se pudo consultar la revocación (sin conexión o con la opción apagada) o si la autoridad no es de confianza.
71. Como usuario, quiero que una firma sea **Documento modificado** si el documento cambió después de firmarse, incluido cualquier cambio posterior que no sea otra firma, un sello de tiempo de documento o datos de validación.
72. Como usuario, quiero que una firma sea **No válida** si su certificado está revocado (a fecha de hoy, sea cual sea la hora declarada), estaba vencido al firmar o no permite firmar documentos.
73. Como usuario, quiero desplegar "Detalles técnicos" para ver el formato (PAdES B-B, B-T, B-LT, B-LTA, o PKCS#7 no PAdES), el algoritmo, la huella del documento, el emisor, el número de serie y la hora (con o sin sello de tiempo).
74. Como usuario, quiero que las firmas PKCS#7 que emite XETID (`adbe.pkcs7.detached`) se verifiquen igual que las PAdES.
75. Como usuario, quiero que un PDF sin firmas me diga "Este PDF no tiene firmas digitales" y me ofrezca "Firmar este documento".
76. Como usuario, quiero "Comprobar de nuevo" en las firmas No comprobadas cuando recupere la conexión.
77. Como usuario, quiero "Abrir otro PDF" y volver a la Mesa.

### Mis certificados

78. Como usuario, quiero ver mis certificados recordados con titular, tipo, autoridad y estado (Vigente, Vence pronto o Vencido).
79. Como usuario, quiero marcar un certificado como predeterminado ("Usar por defecto").
80. Como usuario, quiero quitar un certificado, sobre todo uno vencido ("Ya no sirve para firmar; puedes quitarlo.").
81. Como usuario, quiero añadir otro certificado, que me lleva a Importar.
82. Como usuario, quiero leer dónde se guardan: "Guardados cifrados con tu cuenta de Windows." en Windows, o "en el almacén seguro del teléfono" en Android, "Las contraseñas nunca se guardan."

### Ajustes

83. Como usuario, quiero elegir la carpeta de los firmados (por defecto Documentos\Firmados en Windows y Archivos › FIRMATH › Firmados en Android).
84. Como usuario, quiero cambiar el sufijo del nombre (por defecto "_firmado") y ver el ejemplo "Contrato.pdf → Contrato_firmado.pdf".
85. Como usuario, quiero elegir el tema Claro, Oscuro (Papel nocturno) o Del sistema (por defecto), sabiendo que el PDF siempre se ve con su color real.
86. Como usuario, quiero activar o desactivar "Recordar dónde coloco la firma".
87. Como usuario, quiero activar o desactivar "Comprobar certificados en línea" (activado por defecto), sabiendo que solo consulta si un certificado fue revocado y que el documento nunca sale de mi equipo.
88. Como usuario, quiero activar o desactivar "Añadir sello de tiempo" (activado por defecto) y escribir la "Dirección del servicio de sellado" (vacía por defecto), sabiendo que solo se envía una huella del documento.
89. Como usuario, quiero "Editar mi firma", que me lleva a Crear mi firma.
90. Como usuario, quiero ver la versión ("FIRMATH 1.0 de ATHENDAT · firmath.cu").

### Transversales

91. Como usuario, quiero que todos los errores aparezcan en la pantalla donde ocurren, con una frase, icono más palabra y una salida, nunca en una ventana emergente.
92. Como usuario, quiero que Verificar, Mis certificados y Ajustes tengan un botón para volver a la Mesa.
93. Como usuario de Windows, quiero manejar toda la app con el teclado, con anillo de foco visible.
94. Como usuario de Windows 11, quiero que la ventana se vea nativa: Mica teñido de papel, barra de título propia y controles Fluent con radios Fluent. En Windows 10, fondo papel liso.
95. Como usuario de Android, quiero los botones principales al pie, al alcance del pulgar, y zonas táctiles de al menos 44 px.
96. Como usuario, quiero que todo funcione sin conexión, salvo comprobar la revocación y pedir el sello de tiempo, que son opcionales.
97. Como usuario, quiero que la interfaz nunca use "llave privada", "hash" ni "PKCS" fuera de Detalles técnicos.
98. Como desarrollador de ATHENDAT, quiero cambiar miPDFlib por iText con una línea de registro, sin tocar Core, Presentation ni las apps, para no quedar atado a una biblioteca.
99. Como desarrollador, quiero una batería de contrato que todo motor PDF deba superar, para saber si un motor nuevo es válido.
100. Como desarrollador, quiero añadir intermedios de autoridades cubanas sin cambiar código, para incorporar Softel, Tecnomática, Segurmática y DATYS cuando tengamos sus certificados.

## Implementation Decisions

### Solución y versiones
- Bibliotecas compartidas (Core, Infrastructure, Presentation y los proyectos de motor PDF) en `net10.0;net11.0`. Windows.Common en `net10.0-windows10.0.19041.0;net11.0-windows10.0.19041.0`, con versión mínima de sistema 10.0.14393.0.
- La app WinUI se queda **en .NET 10** (`net10.0-windows10.0.19041.0`, mínimo 10.0.17763) hasta que estén disponibles los paquetes de .NET 11. Usa Windows App SDK 2.x, va empaquetada en MSIX y se publica self-contained.
- La app MAUI es **solo Android** (`net11.0-android`). El código de iOS no se implementa.
- La app WPF queda solo como esqueleto (fase 2).
- Gestión central de paquetes con Directory.Build.props y Directory.Packages.props, nullable activado y .editorconfig.
- Microsoft.Extensions.Hosting y DI en las apps. Un método de extensión compartido registra Core, Infrastructure, el motor PDF y los ViewModels; cada app registra sus servicios de plataforma.

### Motor PDF (ADR 0001 y ADR 0003)
- El puerto `IPdfEngine` vive en Core y solo devuelve hechos y operaciones de bajo nivel, sin decisiones:
  - `Abrir(ruta, contraseñaPdf?)` → documento con:
    - páginas y su geometría (MediaBox, CropBox y rotación);
    - campos de firma con página y rectángulo;
    - nivel DocMDP;
    - si está cifrado;
    - si fue reparado al abrirlo;
    - lista de revisiones con el tipo de cada cambio: firma, sello de documento, DSS, metadatos u otro.
  - `LeerFirma(campo)` → ByteRange, bytes del CMS y SubFilter.
  - `Firmar(petición)` → la petición lleva el hash ya elegido, la página y el rectángulo (o nada si es invisible), el PNG de la apariencia, un callback de firma externa y un callback opcional de sello de tiempo. El motor escribe una revisión incremental.
- Implementaciones, cada una en su propio proyecto:
  - `MiPdfEngine` (miPDFlib 1.5.0, con la 1.4.0 como versión segura). Es la que se usa en las apps.
  - `ITextEngine` (iText 9.8, portado de la demo). No se incluye en las apps.
- El motor se elige al compilar con `services.AddFirmathPdf<TMotor>()`. Ningún tipo de miPDFlib ni de iText sale de su proyecto.
- Mostrar páginas no forma parte del motor: es `IPdfPageRenderer`, con Windows.Data.Pdf en Windows y PdfRenderer en Android.

### Core (reglas de FIRMATH, independientes del motor)
- **Entidades:** Documento, Firma, Certificado, Apariencia, Colocación y Resultado de verificación, con el vocabulario del glosario.
- **Puertos:**
  - `IPdfEngine`, `ISignatureVerifier` (la comprobación del CMS);
  - `ICertificateStore`, `IRevocationChecker`, `ITimestampClient`, `IPdfPageRenderer`;
  - `ISettingsStore`, `IRecentDocumentsStore`, `IClock`.
- **Casos de uso:**
  - **ImportarCertificado:** abre el PKCS#12 con la contraseña en memoria. Rechaza los certificados sin `digitalSignature` ni `nonRepudiation` y los vencidos. Deduce persona natural o jurídica con la heurística de la demo. Lo recuerda si se pide.
  - **CrearApariencia:** guarda el trazo o el texto con su estilo o la imagen, más las opciones de datos que la acompañan y el logo. El PNG final lo genera cada app con `IAppearanceRenderer`, a 300 ppp.
  - **ColocarFirma:**
    - valida que la colocación no se solape con un campo de firma existente;
    - bloquea si hay DocMDP P=1;
    - convierte coordenadas con CropBox y rotación usando la geometría portada de la demo;
    - propone la colocación recordada si el número de páginas y el tamaño de la página coinciden.
  - **FirmarDocumento:**
    1. Comprueba la vigencia y el uso del certificado.
    2. Elige el hash según la clave: SHA-256 para RSA y P-256, SHA-384 para P-384, SHA-512 para P-521.
    3. Construye un CMS `ETSI.CAdES.detached` con `signing-certificate-v2`, sin `signing-time`, incluyendo los intermedios del .p12.
    4. Si el sello de tiempo está activado y hay dirección, lo pide; si falla, firma en B-B y lo indica en el resultado.
    5. Escribe en un temporal, lo verifica y solo entonces lo renombra, añadiendo «(n)» si el nombre ya existe.
    6. Añade el firmado a recientes.
  - **VerificarDocumento:**
    1. Si el documento fue reparado al abrirlo → PDF dañado.
    2. Para cada firma comprueba la integridad con su propio cálculo sobre el ByteRange y el CMS, sin fiarse del veredicto del motor.
    3. Construye la cadena solo con las anclas incluidas, sin el almacén del sistema (ADR 0002).
    4. Comprueba la vigencia a la hora del sello de tiempo o, si no hay, a la hora declarada.
    5. Consulta la revocación siempre a fecha de hoy, si el ajuste lo permite.
    6. Analiza las revisiones posteriores a la firma: solo se permiten firmas, sellos de documento y DSS; cualquier otro cambio cuenta como Documento modificado.
    7. Asigna uno de los cuatro estados.
  - **GestionarCertificados:** lista los certificados recordados, el predeterminado y los quita. Marca «vence pronto» cuando faltan 30 días o menos.
- Core no contiene textos de interfaz: devuelve enums y datos, y los textos viven en Presentation.

### Infrastructure (independiente del motor)
- **CMS:** con .NET y BouncyCastle (MIT).
- **Lectura de PKCS#12.**
- **Revocación** (`IRevocationChecker`): primero OCSP, si falla CRL, con BouncyCastle. Si el ajuste está apagado o no hay red, devuelve «no comprobado».
- **Cliente RFC 3161** (`ITimestampClient`). B-T queda implementado; no hay dirección por defecto.
- **Anclas de confianza:** se cargan desde una carpeta de recursos incluida en la app, para añadir intermedios sin cambiar código.
  - Primera versión: la raíz nacional «Autoridad de Certificación Servicio Central Cifrado», «Autoridad de Certificación de la Empresa XETID» y «Autoridad Certificadora XETID». Esta última venció el 19-04-2026 y se conserva para validar firmas antiguas.
  - Son solo certificados públicos, exportados del almacén CurrentUser\Root del equipo del desarrollador.

### Presentation
- ViewModels con CommunityToolkit.Mvvm, compartidos por las dos apps. La Mesa y Colocar pueden tener variante móvil.
- Los ViewModels no exponen tipos de interfaz: solo bool, enums, string, byte[] o Stream.
- **Servicios de plataforma:** `INavigationService`, `IFilePicker`, `IDispatcher`, `IThemeService`, `IShareService`, `IShellIntegration`, `IAppearanceRenderer` e `IPdfPageRenderer`.
- **Navegación por ViewModel** (`NavigateTo<TViewModel>(parámetro)`):
  - Pila de una sola rama: Mesa → Colocar → Confirmar → Firmado.
  - Al llegar a Firmado, la pila se vacía hasta la Mesa.
  - Verificar, Mis certificados y Ajustes se abren desde la Mesa y vuelven a ella.
  - La Bienvenida aparece solo si no hay certificado recordado ni apariencia.
- **Textos:** en .resx (español), exactamente como en los diseños, con estas correcciones aprobadas:
  - "Renuévalo" en todas partes.
  - El aviso de la Mesa dice "Tu certificado vence el {fecha}." con un solo certificado recordado, y "Tu certificado de {titular} vence el {fecha}." con varios.
  - Se quita el interruptor "Firmar desde Compartir" de los Ajustes de móvil.
- **Textos nuevos aprobados:**
  - Ajustes: "Añadir sello de tiempo"; "Pide la hora exacta a un servicio de sellado. Solo se envía una huella del documento; el documento nunca sale de tu PC." (o "de tu teléfono"); "Dirección del servicio de sellado".
  - Firmado: "Firmado sin sello de tiempo: la hora es la de tu equipo."
  - Colocar: "No admite más firmas"; "Quien firmó este documento no permite añadir firmas."; salida "Ver firmas".
  - Verificar: "Ya no encontramos este archivo."
- **Ajustes guardados:**
  - carpeta de destino y sufijo (por defecto "_firmado");
  - tema (por defecto Del sistema);
  - recordar colocación;
  - comprobar en línea (por defecto activado);
  - sello de tiempo (por defecto activado) y dirección del servicio (por defecto vacía);
  - la última colocación;
  - los últimos 10 recientes.

### Windows.Common y WinUI
- **Almacén de certificados:** el .p12 tal cual, cifrado además con DPAPI de CurrentUser. Las páginas se muestran con Windows.Data.Pdf.
- **Menú del Explorador "Firmar con FIRMATH":** siempre activo y en la fase 1. Usa IExplorerCommand con la identidad del paquete MSIX y la entrada clásica de respaldo. Abre directamente en Colocar.
- **Estilo:**
  - controles nativos de WinUI con sus recursos de tema redefinidos con los tokens FIRMATH (el color de acento pasa a ser tinta);
  - radios Fluent: 4 px en controles y 8 px en superficies;
  - Mica teñido con papel (opacidad aproximada de 0,85) y superficies papel-hoja opacas, sin grano; en Windows 10, papel liso;
  - barra de título propia;
  - letra: Segoe UI Variable para la interfaz y Fraunces para los títulos y la palabra FIRMATH;
  - iconos Segoe Fluent Icons;
  - errores con controles en la propia pantalla, como InfoBar, nunca en diálogos.
- **Tokens:** se traducen a ResourceDictionary claro y oscuro con los mismos nombres: tinta, tinta-profunda, tinta-media, tinta-lavada, sobre-tinta, papel, papel-hoja, pliegue, grafito, grafito-suave, sello-valido, ambar, lacre, esp-1 a esp-8, sombra-hoja, dur-paso, dur-trazo y dur-secado.

### MAUI (Android)
- **Almacén de certificados:** los bytes del .p12 cifrados con AES-GCM, con la clave en Android Keystore.
- **Páginas:** se muestran con PdfRenderer.
- **Compartir:** FIRMATH es destino de Compartir para PDF y .p12/.pfx.
- **Firmados:** se guardan en Documents/FIRMATH/Firmados mediante MediaStore. Para los recientes se guarda un permiso persistente sobre la URI de cada archivo.
- **Interfaz:** se usa el sistema de diseño FIRMATH tal cual: radios 6 y 8, fuente del sistema para la interfaz, Fraunces en los títulos y los dos temas, Papel y Papel nocturno.
- Firma con el dedo y navegación con Shell, sin pestañas.

### Fuentes
- Fraunces, Caveat, Nothing You Could Do y Reenie Beanie (todas OFL) se incluyen en las dos apps.

## Testing Decisions

- **Qué es una buena prueba:** comprueba lo que se ve desde fuera (el archivo firmado, el estado de verificación, lo que expone un ViewModel y adónde navega), no cómo está hecho por dentro. Usa PDF y certificados autofirmados RSA 2048, P-256 y P-384 generados en la propia prueba, en una carpeta temporal. Nunca certificados reales.
- **S1 - Casos de uso de Core, con el motor y la criptografía reales:** `MiPdfEngine`, el CMS y BouncyCastle reales. Solo se simulan `IClock`, `IRevocationChecker`, `ITimestampClient` (una TSA local con BouncyCastle), y `ICertificateStore`, `ISettingsStore` e `IRecentDocumentsStore` en memoria. Aquí se prueban:
  - el hash según la clave;
  - DocMDP P=1 bloquea la firma;
  - el solapamiento;
  - el original no cambia y el firmado empieza con sus mismos bytes;
  - el «(n)» en el nombre;
  - la vuelta a B-B con aviso si falla la TSA;
  - los cuatro estados, incluidos los metadatos cambiados después de firmar (Documento modificado), el `/DSS` que no tapa cambios y la revocación a fecha de hoy con hora declarada antigua (No válida);
  - una autoridad desconocida da No comprobada;
  - un PDF reparado da PDF dañado;
  - el certificado sin uso de firma se rechaza;
  - los 30 días de "vence pronto";
  - la colocación recordada.
- **S2 - Batería de contrato de `IPdfEngine`:** las 35 pruebas del prototipo de evaluación, convertidas en una batería abstracta que se ejecuta contra `MiPdfEngine` y contra `ITextEngine`. Cubre firma incremental, segunda firma, manipulación, firma visible e invisible con CropBox y rotación, campos existentes, tipos de cambio por revisión, DocMDP, cifrado, sello de tiempo y PKCS#7. La verificación independiente del ByteRange y del CMS se porta de la demo.
- **S3 - ViewModels de Presentation, con Core y el motor reales:** se simulan `INavigationService`, `IFilePicker`, `IDispatcher`, `IShareService`, `IThemeService` e `IAppearanceRenderer`. Aquí se prueban:
  - el flujo completo de la primera vez y de una firma;
  - la pila de navegación;
  - los textos exactos de los diseños;
  - los errores dentro de la pantalla;
  - Continuar activo o no, y "Firmando…";
  - el aviso de firmas existentes en Colocar;
  - la Bienvenida solo la primera vez;
  - los ajustes y sus valores por defecto;
  - el reciente que ya no existe.
- **Precedentes:** las pruebas de la demo de ComiteCelimar (generación de PFX autofirmados, verificador independiente, pruebas de manipulación) y el prototipo de evaluación de miPDFlib.
- **Comprobación manual en la fase 1:**
  - almacén con DPAPI y con Android Keystore;
  - Windows.Data.Pdf y PdfRenderer;
  - menú del Explorador y Compartir en Android;
  - Mica en Windows 11 y fondo liso en Windows 10;
  - vistas XAML en los dos temas;
  - abrir el firmado en Adobe Reader;
  - firma real con el certificado XETID del desarrollador, solo a mano y con una variable de entorno, como en la demo.

## Out of Scope

- La app WPF (fase 2): solo el esqueleto.
- iOS: no se implementa el código de Keychain ni de PDFKit.
- .NET 11 en WinUI, hasta que estén disponibles sus paquetes.
- PAdES B-LT y B-LTA al firmar (Verificar sí los reconoce).
- PDF/A.
- Una dirección de sellado de tiempo por defecto, hasta que se confirme una cubana.
- La apariencia vectorial dentro del PDF: es un PNG generado por la app.
- La compilación AOT de Android (pendiente de prueba).
- Pruebas automáticas de los adaptadores de plataforma y de las vistas.
- Logotipo definitivo: mientras tanto se usa "FIRMATH" en Fraunces y color tinta.

## Further Notes

- **Fuentes de verdad:**
  - diseño móvil: https://claude.ai/artifact/Vu9WAfKV5UrXv4ffhuuRX5
  - diseño de Windows: https://claude.ai/artifact/TUNRKYJxArkaQudFYwAQa6
  - sistema de diseño: https://claude.ai/artifact/4Qsif8BjbxGR3rCJjVXMgm
  - glosario: GLOSSARY.md
  - ADR 0001 (miPDFlib con iText de respaldo), 0002 (confianza solo en las autoridades cubanas incluidas) y 0003 (motor intercambiable con las reglas en Core)
  - informe de la demo: docs/research
  - evaluación de miPDFlib: .scratch/mipdflib-eval
- **Pendientes externos:**
  - certificados intermedios de Softel, Tecnomática, Segurmática y DATYS, y saber si cuelgan de la raíz nacional;
  - una TSA cubana;
  - si las autoridades ofrecen OCSP o CRL accesibles;
  - si la normativa exige PDF/A o B-LT;
  - validar el firmado en Adobe Reader y Foxit.
- **Orden de implementación:**
  1. Ajustar la solución hasta que compile y pasen las pruebas.
  2. Core.
  3. Motores PDF y la batería de contrato.
  4. Infrastructure.
  5. Presentation.
  6. WinUI.
  7. MAUI.
- **Tareas que miPDFlib no resuelve y debe cubrir Core:** el hash según la clave, la regla de cambios permitidos, el bloqueo con DocMDP P=1 y tratar un PDF reparado como dañado. Están en el ADR 0001.
