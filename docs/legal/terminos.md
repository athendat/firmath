# Términos y condiciones de FIRMATH

Versión 1.0 · Vigentes desde el [FECHA DE PUBLICACIÓN DE FIRMATH 1.0]

**En corto:** FIRMATH es gratuita y de código abierto (AGPL-3.0). Firma tus PDF en tu equipo con tu propio certificado. Tú cuidas tu certificado y su contraseña. El nombre y el logo de FIRMATH son de ATHENDAT.

## 1. Quiénes somos y qué aceptas

FIRMATH es una aplicación de ATHENDAT S.R.L., sociedad mercantil cubana con NIT 50004367006, inscrita en el Registro Mercantil Territorial de La Habana (Inscripción Primera de 26 de abril de 2023, Tomo CXXIX, Folio 81, Hoja 2524), con domicilio social en calle La Sola no. 307, entre Santa Catalina y Milagros, Santos Suárez, Diez de Octubre, La Habana, CP 10700.

Estos términos se aplican a las versiones de FIRMATH que publica ATHENDAT («versiones oficiales») y al sitio firmath.cu. Al aceptarlos en el instalador o en el primer arranque, aceptas estos términos, la Política de privacidad y el Descargo de responsabilidad, en la versión que acompaña a la app. Si no estás de acuerdo, no la instales o desinstálala.

Para aceptarlos debes ser mayor de 18 años o tener capacidad legal para obligarte.

## 2. Qué es FIRMATH

FIRMATH es una aplicación gratuita para Windows y Android que firma digitalmente documentos PDF con un certificado de la Infraestructura de Llave Pública de Cuba y comprueba las firmas de los PDF que recibes.

Cada firma crea un archivo nuevo: el original no cambia. Si el PDF ya tenía firmas, se conservan. Si lo configuras, FIRMATH añade un sello de tiempo.

FIRMATH no es una autoridad de certificación: no emite, renueva ni revoca certificados, ni comprueba la identidad de nadie.

## 3. Licencia del software

FIRMATH es software libre. Su código fuente está en github.com/athendat/firmath y se publica bajo la Licencia Pública General Affero de GNU, versión 3 (AGPL-3.0). Esa licencia te permite usar, estudiar, copiar, modificar y redistribuir FIRMATH con las condiciones que ella fija. Por ejemplo, si distribuyes una versión modificada, debes publicar su código bajo la misma licencia.

Estos términos no limitan ningún derecho que te dé la AGPL. En todo lo que se refiere al software, prevalece la AGPL.

FIRMATH incluye componentes de terceros, cada uno con su propia licencia; entre ellos, la biblioteca iText, también bajo AGPL. La lista está en «Acerca de» dentro de la app y en el archivo NOTICE del repositorio.

## 4. Nombre y marca

La AGPL no incluye el nombre FIRMATH, su logo, su icono ni la marca ATHENDAT. Puedes mencionarlos para referirte a la app. Si distribuyes una versión modificada, cámbiale el nombre y el icono, y no la presentes como versión oficial ni como hecha o respaldada por ATHENDAT. Los detalles están en la Política de marca publicada en firmath.cu.

## 5. Descargas oficiales

Las versiones oficiales solo se publican en firmath.cu y en la sección «Releases» del repositorio. Con cada versión publicamos su huella SHA-256. El instalador de Windows va firmado por ATHENDAT y el de Android, con el certificado de ATHENDAT cuya huella figura en firmath.cu.

Una copia obtenida en otro sitio puede estar alterada. ATHENDAT no responde por copias que no sean oficiales.

## 6. Qué necesitas

- Windows 10 versión 22H2 o Windows 11, o un teléfono o tableta con Android 7.0 o superior y procesador arm64-v8a o armeabi-v7a.
- Un certificado digital vigente en archivo .p12 o .pfx, emitido por una autoridad de certificación de la Infraestructura de Llave Pública de Cuba, y su contraseña.
- Conexión a internet solo si activas el sello de tiempo.

FIRMATH confía en las autoridades de certificación cuya cadena termina en la raíz nacional incluida en la app. Hoy está comprobado con certificados de XETID; las demás autoridades cubanas (Softel, Tecnomática, Segurmática y DATYS) están pendientes de comprobar. La lista de autoridades comprobadas está en firmath.cu.

## 7. Sistemas sin soporte del fabricante

Microsoft dejó de dar soporte general a Windows 10 el 14 de octubre de 2025, y Android 7 ya no recibe parches de seguridad de Google. Mantendremos FIRMATH en esos sistemas mientras sea técnicamente viable. Si dejamos de hacerlo, lo anunciaremos en firmath.cu y en las notas de versión con al menos 3 meses de antelación. Las versiones instaladas seguirán funcionando, pero sin correcciones.

## 8. Tus compromisos

- Firmar solo con tu propio certificado y solo documentos que tienes derecho a firmar. Si firmas en nombre de una empresa u otra persona, debes tener facultades para hacerlo; FIRMATH no lo comprueba.
- Leer el documento completo antes de firmarlo.
- Guardar tu certificado y su contraseña y no compartirlos. Si crees que alguien más los tiene, pide a tu autoridad de certificación que revoque el certificado.
- Cumplir las normas de tu autoridad de certificación, recogidas en su Declaración de Prácticas de Certificación.
- No usar como apariencia de tu firma la de otra persona (su imagen, su trazo o su nombre escrito). La apariencia es solo una representación visible: lo que identifica a quien firma es el certificado.
- Mantener correctas la fecha y la hora de tu equipo.
- Usar FIRMATH de forma lícita, sin suplantar a nadie.

## 9. Fecha y hora de la firma

Si no usas sello de tiempo, la firma registra la fecha y la hora del reloj de tu equipo. Si configuras un servicio de sello de tiempo (TSA), la hora la certifica ese servicio; FIRMATH le envía solo una huella del documento, nunca el documento. ATHENDAT no ofrece servicio de sello de tiempo.

## 10. Verificación de firmas

Al comprobar un PDF, FIRMATH muestra para cada firma uno de cuatro estados: «Válida», «No comprobada», «Documento modificado» o «No válida». El resultado es «No comprobada» si la autoridad que emitió el certificado no está entre las incluidas. FIRMATH todavía no comprueba en línea si un certificado fue revocado, así que en esta versión una firma de una autoridad incluida también aparece como «No comprobada». Otros lectores de PDF pueden mostrar resultados distintos; el Descargo de responsabilidad explica por qué.

## 11. Actualizaciones y soporte

FIRMATH no busca actualizaciones por su cuenta. Las publicamos en los canales oficiales y tú decides cuándo instalarlas. Solo la última versión recibe correcciones. Damos soporte por correo en soporte@athendat.site, sin plazo de respuesta garantizado.

## 12. Tus documentos y tus aportes

Tus documentos son tuyos: ATHENDAT no recibe ni adquiere derecho alguno sobre lo que firmas. Si contribuyes código al repositorio, la contribución se rige por el acuerdo de contribución (CLA) publicado allí. Si nos envías ideas o sugerencias, podemos usarlas libremente y sin obligación alguna contigo.

## 13. Gratuidad y continuidad

FIRMATH es gratuita. Podemos mejorarla, cambiarla o dejar de publicar versiones. Como su código es abierto, cualquiera podrá seguir usándolo y mantenerlo según la AGPL. Los documentos que ya hayas firmado no dependen de que sigamos publicando la app.

## 14. Garantía y responsabilidad

FIRMATH se ofrece sin garantía, en la medida en que lo permita la ley, como establecen las secciones 15 y 16 de la AGPL. Los límites de nuestra responsabilidad están en el Descargo de responsabilidad, que forma parte de estos términos.

## 15. Cambios en estos términos

Cada versión de FIRMATH incluye sus textos legales, con su número de versión y su fecha. Publicaremos cualquier cambio en firmath.cu y en el repositorio al menos 3 meses antes de la versión de la app que lo incorpore. Los textos nuevos solo se te aplican cuando instalas esa versión y los aceptas. Si no los aceptas, puedes seguir con la versión que tienes, bajo los textos que aceptaste. Las versiones anteriores de estos textos se conservan en firmath.cu.

## 16. Orden entre documentos

Estos términos, la Política de privacidad y el Descargo de responsabilidad se leen juntos. Sobre el software prevalece la AGPL; sobre datos personales, la Política de privacidad.

## 17. Uso por tu cuenta y riesgo, y ley aplicable

FIRMATH es un producto gratuito y de código abierto. Usarla no crea un contrato de servicio con ATHENDAT ni ninguna obligación de pago: la usas por tu cuenta y riesgo, con los derechos y las condiciones de la AGPL y de estos textos. Por eso ATHENDAT no atiende reclamaciones sobre FIRMATH. Si encuentras un fallo, puedes informarlo en el repositorio o en soporte@athendat.site, sin compromiso de respuesta; los fallos de seguridad, en seguridad@athendat.site. Estos textos se rigen por las leyes de la República de Cuba, sin perjuicio de los derechos que la ley te reconozca y que no se puedan renunciar.

## 18. Disposiciones finales

- Si una cláusula resulta inválida, las demás siguen vigentes.
- Que no exijamos una cláusula en un momento no significa que renunciemos a ella.
- ATHENDAT puede ceder la gestión de FIRMATH a otra entidad; lo anunciaremos en firmath.cu.
- No respondemos por incumplimientos debidos a causas fuera de nuestro control, como cortes de electricidad o de comunicaciones.
- Te avisaremos por la app, en firmath.cu o en el repositorio. Tú puedes escribirnos a las direcciones del punto 19.

## 19. Contacto

Soporte: soporte@athendat.site · Privacidad: privacidad@athendat.site · Seguridad: seguridad@athendat.site · Teléfono: +53 5095 2149
