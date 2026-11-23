# Política de privacidad de FIRMATH

Versión 1.0 · Vigente desde el [FECHA DE PUBLICACIÓN DE FIRMATH 1.0]

**En corto:** FIRMATH firma en tu equipo. No necesitas cuenta, no hay telemetría y ATHENDAT no recibe tus documentos, tu certificado ni tu contraseña. Solo hay dos conexiones, y las dos son opcionales: la comprobación de revocación y el sello de tiempo.

## 1. Quién es responsable

ATHENDAT S.R.L., sociedad mercantil cubana con NIT 50004367006 y domicilio social en calle La Sola no. 307, entre Santa Catalina y Milagros, Santos Suárez, Diez de Octubre, La Habana, CP 10700. Es la responsable de FIRMATH y del sitio firmath.cu. Para cualquier asunto de privacidad, escríbenos a privacidad@athendat.site.

## 2. Lo que FIRMATH guarda en tu equipo

FIRMATH guarda estos datos en la carpeta privada de la app, en tu computadora o tu teléfono. ATHENDAT no tiene acceso a ellos.

- **Tus documentos.** FIRMATH abre el PDF y guarda la copia firmada en la carpeta que elijas. Bórralos como cualquier archivo.
- **Tu certificado.** Solo si eliges recordarlo: el archivo .p12 o .pfx tal como te lo dio tu autoridad, cifrado con una clave de Android Keystore en Android y con la protección de datos de tu usuario de Windows (DPAPI) en Windows. Lo quitas en «Mis certificados».
- **Tu contraseña.** No se guarda: se usa al firmar y se descarta.
- **La apariencia de tu firma.** El trazo, el nombre escrito o la imagen que elijas, con los datos que añadas (lugar, motivo, logo).
- **Ajustes y colocación.** Tus preferencias y dónde sueles colocar la firma.
- **Firmados recientes.** Los 10 últimos: ruta, nombre del archivo, página de la firma y fecha.
- **Aceptación de estos textos.** La versión que aceptaste y cuándo.

Al desinstalar FIRMATH se borra su carpeta privada, con todo lo anterior. Los PDF firmados quedan donde los guardaste.

**Copias de seguridad.** En Android, si tienes activada la copia de seguridad de Google, el sistema puede copiar tus ajustes y la colocación recordada. FIRMATH excluye de esa copia los certificados, la apariencia de tu firma y la lista de recientes. En Windows, si guardas tus PDF o tu certificado en una carpeta sincronizada (por ejemplo, OneDrive), salen de tu equipo hacia ese servicio; esa decisión es tuya.

## 3. Lo que va dentro del PDF firmado

Quien reciba tu PDF firmado podrá ver estos datos, porque forman parte de la firma:

- los datos de tu certificado: tu nombre, el número de serie y, si el certificado los incluye, tu organización, cargo o correo;
- la fecha y la hora de la firma y, si las añades, el lugar y el motivo;
- la apariencia visible, si elegiste una;
- en los metadatos del archivo, que se generó con FIRMATH y con la biblioteca iText.

Revisa qué datos incluye tu certificado antes de firmar documentos que vayas a publicar.

## 4. Cuándo se conecta FIRMATH a internet

FIRMATH solo se conecta en estos dos casos, y los dos se activan en Ajustes:

- **Comprobar certificados en línea** (apagado al instalar). Para saber si un certificado fue revocado, FIRMATH consulta la dirección que figura en el propio certificado, que pertenece a la autoridad que lo emitió. Por OCSP envía el emisor y el número de serie del certificado; si descarga la lista de revocación (CRL), no envía datos del certificado. Esto ocurre al firmar y también al comprobar las firmas de otras personas, cuyo certificado se consulta igual.
- **Sello de tiempo** (sin servicio configurado al instalar). Si escribes la dirección de un servicio de sello de tiempo, FIRMATH le envía una huella del documento y un número aleatorio. Nunca el documento.

En las dos consultas, el servidor que responde ve tu dirección IP y la hora de la consulta, y trata esos datos según sus propias normas. FIRMATH no hace ninguna otra conexión: no envía estadísticas de uso, informes de errores ni publicidad, y no busca actualizaciones. Los enlaces a estos textos y al código fuente se abren en tu navegador solo si los pulsas.

## 5. Permisos que pide la app

- **Android.** Internet y estado de la red, solo para las dos conexiones opcionales. Almacenamiento, solo en Android 7 a 9, para guardar el PDF firmado en Documentos. Para fotografiar una firma en papel usa la app de cámara del teléfono: FIRMATH no pide permiso de cámara.
- **Windows.** FIRMATH añade la opción «Firmar con FIRMATH» al menú del Explorador. Se quita al desinstalar.

## 6. El sitio firmath.cu y las descargas

El sitio no pide registrarte, no usa cookies y no usa herramientas de analítica. Está alojado en servidores ubicados en Cuba. La tipografía del sitio se carga desde Google Fonts, un servicio de Google con servidores fuera de Cuba: al abrir una página, tu navegador le pide la fuente a Google, que recibe tu dirección IP y los datos técnicos de tu navegador y los trata según su propia política de privacidad. El sitio no carga ningún otro recurso de terceros. Como cualquier servidor web, el nuestro guarda datos técnicos de cada visita (dirección IP, navegador, página, fecha y hora) para mantener el sitio seguro. Los conservamos 30 días [VALIDAR CON ASESOR LEGAL] y después los borramos.

También publicamos las versiones en GitHub, un servicio de GitHub Inc. con servidores fuera de Cuba. Si descargas desde ahí, GitHub trata los datos de tu descarga según su propia política de privacidad.

## 7. Si nos escribes

Si nos escribes a soporte@, privacidad@ o seguridad@athendat.site, o nos llamas, usamos tu nombre, tu correo y lo que nos cuentes solo para responderte. Los buzones están en servidores ubicados en Cuba. Conservamos la conversación hasta 12 meses después de cerrarla [VALIDAR CON ASESOR LEGAL], salvo que la ley nos obligue a guardarla más tiempo.

## 8. Con quién compartimos datos

Con nadie. No vendemos, alquilamos ni cedemos datos personales. Solo los entregaríamos a una autoridad si una norma o una orden competente nos obliga. Las autoridades de certificación y los servicios de sello de tiempo que consulta FIRMATH reciben los datos descritos en el punto 4 directamente de tu equipo, no a través de ATHENDAT.

## 9. Datos de otras personas en tus documentos

Los PDF que firmas pueden contener datos de otras personas. FIRMATH los trata solo en tu equipo y ATHENDAT no tiene acceso a ellos. Eres tú quien decide qué firmas y a quién lo envías, y quien responde de ello.

## 10. Base legal y tus derechos

Tratamos los datos de acuerdo con el artículo 97 de la Constitución de la República de Cuba, la Ley 149/2022 «De Protección de Datos Personales», la Resolución 58/2022 del Ministerio de Comunicaciones y su normativa complementaria.

Puedes pedirnos en cualquier momento acceder a los datos tuyos que tengamos, corregirlos, actualizarlos o cancelarlos. Escríbenos a privacidad@athendat.site; te responderemos en un plazo de 15 días hábiles [VALIDAR CON ASESOR LEGAL]. Los datos que FIRMATH guarda en tu equipo no los tenemos nosotros: los controlas y borras tú, como se explica en el punto 2.

## 11. Seguridad

Ciframos el certificado que eliges recordar y nunca guardamos su contraseña. La protección final está en tus manos: bloquea tu equipo con contraseña, mantén tu sistema actualizado, guarda una copia de tu certificado en un lugar seguro y no compartas su contraseña. Si detectamos un incidente de seguridad que afecte a datos personales que tratamos, lo notificaremos a las autoridades competentes y, cuando proceda, a las personas afectadas.

## 12. Menores de edad

FIRMATH no está dirigida a menores de 18 años.

## 13. Cambios en esta política

Cada versión de FIRMATH incluye esta política con su número de versión y su fecha. Publicaremos cualquier cambio en firmath.cu y en el repositorio al menos 3 meses antes de la versión que lo incorpore, y solo se te aplicará cuando instales esa versión y lo aceptes. Las versiones anteriores se conservan en firmath.cu.
