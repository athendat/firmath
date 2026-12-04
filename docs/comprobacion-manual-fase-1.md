# Comprobación manual de la fase 1

Lista para marcar a mano antes de dar la fase 1 por terminada (ticket 22). Lo automatizable ya está cubierto por las pruebas; esto es lo que solo se ve con los ojos, el teclado y otros programas.

Anota al lado de cada punto la fecha, el equipo y lo que viste. Si algo falla, abre una incidencia en `.scratch/firmath-fase-1/issues/`.

## 0. Cómo desplegar para probar en Windows

```powershell
dotnet build src/Firmath.App.WinUI -c Debug -p:Platform=x64
winapp run src/Firmath.App.WinUI/bin/x64/Debug/net10.0-windows10.0.19041.0/win-x64 --detach
```

Para Android, despliega la app MAUI (`net11.0-android`) en un teléfono o emulador con Android reciente.

## 1. Windows: teclado y anillo de foco

Sin tocar el ratón, en cada pantalla (Bienvenida, Importar, Crear firma, Mesa, Colocar, Confirmar, Firmado, Verificar, Mis certificados, Ajustes):

- [ ] Tab y Mayús+Tab recorren todos los controles en un orden lógico, sin trampas de foco.
- [ ] El anillo de foco se ve en Claro y en Oscuro.
- [ ] Enter y Espacio activan botones, pestañas y casillas.
- [ ] Colocar: la firma se mueve con las flechas y se cambia de tamaño con el teclado; Esc y Atrás funcionan.
- [ ] Mesa: se elige un archivo y se abre un reciente solo con teclado.
- [ ] Crear firma: las pestañas Dibujar, Escribir e Imagen y la elección de estilo de letra se operan con teclado.
- [ ] Ningún error aparece en una ventana emergente: siempre en la pantalla donde ocurre (probar contraseña incorrecta, archivo no válido, carpeta sin permiso).

## 2. Windows: tamaños y escalado

Repetir un recorrido completo (importar, crear firma, colocar, firmar, verificar) en cada combinación:

| Ventana | 100 % | 125 % | 150 % |
|---|---|---|---|
| 1280×800 | [ ] | [ ] | [ ] |
| 1024×640 | [ ] | [ ] | [ ] |

En cada una: nada se corta, no hay barras de desplazamiento horizontales, los botones principales siguen visibles y los textos no se solapan.

## 3. Fondo según versión de Windows

- [ ] Windows 11: la ventana usa Mica.
- [ ] Windows 10: papel liso (sin Mica), sin parpadeos.

## 4. Temas y movimiento

- [ ] La app de Windows ofrece «Claro», «Oscuro» y «Sistema» en Ajustes; el cambio se aplica al instante y se conserva al reabrir. Los pasos detallados de cada tema están en el punto 13.
- [ ] La app de Android ofrece «Claro», «Oscuro» y «Sistema» en Ajustes, con los pasos de cada tema en el punto 10 («Temas»).
- [ ] Un ajustes.json antiguo con «Claro» u «Oscuro» conserva ese tema; uno con «ComoWindows», «DelSistema» o un valor desconocido se abre como «Sistema», sin error.
- [ ] El PDF siempre se ve con su color real.
- [ ] Con la reducción de movimiento activada en el sistema (Windows: Accesibilidad > Efectos visuales > Efectos de animación; Android: Quitar animaciones) no hay animaciones en ninguna de las dos apps.

## 5. Firma a mano y letra manuscrita

- [ ] Dibujar la firma con el ratón (Windows): el trazo es fluido y Borrar la limpia.
- [ ] Escribir: cada estilo de letra manuscrita se ve bien en la vista previa y en la página.
- [ ] La firma guardada se reabre al editar «Editar mi firma».

## 6. Lectores externos

Con documentos firmados por FIRMATH:

- [ ] Adobe Reader: firma visible, aparece como íntegra (sin aviso de modificada).
- [ ] Adobe Reader: firma invisible, íntegra.
- [ ] Foxit: firma visible, íntegra.
- [ ] Foxit: firma invisible, íntegra.
- [ ] Documento firmado dos veces (firma progresiva) abierto en ambos: la primera firma sigue íntegra y la segunda también.
- [ ] PDF etiquetado firmado dos veces: la primera firma no sale como modificada.

Es normal que un lector marque la autoridad como no confiable si no tiene instaladas las raíces cubanas; lo que importa es que la firma no salga como modificada.

## 7. Firma real con el certificado XETID

Solo a mano. El certificado `.p12` personal nunca se copia al repositorio ni se usa en pruebas automáticas.

1. Deja el archivo donde está (por ejemplo, Descargas) y anota su ruta solo en la sesión de la terminal, sin guardarla en ningún archivo del repo:

   ```powershell
   $env:FIRMATH_CERT_XETID = "C:\ruta\a\mi-certificado.p12"
   ```

   (FIRMATH no lee esta variable: sirve para tener la ruta a mano y pegarla en el selector de archivos.)
2. Escribe la contraseña a mano en la app; no la pegues en ningún archivo.
3. Comprobar:
   - [ ] Importar acepta el certificado y muestra titular, emisor «XETID», validez y tipo correctos.
   - [ ] Firmar un PDF real termina bien y guarda la copia en la carpeta de firmados.
   - [ ] Verificar muestra la firma como válida o, si falta la raíz de la autoridad, como no comprobada (nunca como modificada).
   - [ ] Adobe Reader y Foxit abren el resultado con la firma íntegra.
4. Al terminar: `Remove-Item Env:FIRMATH_CERT_XETID` y `git status` limpio.

## 8. Menú del Explorador «Firmar con FIRMATH»

- [ ] Windows 11: clic derecho sobre un PDF muestra «Firmar con FIRMATH» en el menú moderno y abre la app con ese PDF.
- [ ] Windows 11: también aparece en «Mostrar más opciones».
- [ ] Windows 10: aparece en el menú clásico y abre la app con ese PDF.
- [ ] Con la app ya abierta, el PDF se lleva a la ventana existente (no se abre una segunda).
- [ ] No aparece sobre archivos que no son PDF.
- [ ] Sin certificado guardado, la app lleva a Importar y después al PDF.

## 9. Acceso controlado a carpetas

- [ ] Con «Acceso controlado a carpetas» activado (Seguridad de Windows > Protección contra virus y amenazas > Protección contra ransomware), firmar con la carpeta por defecto `C:\Users\<usuario>\FIRMATH\Firmados` (fuera de las carpetas protegidas): ¿se guarda sin que Windows lo bloquee?
- [ ] Si lo bloquea, el mensaje es el de «Sin permiso para guardar», con salida «Elegir carpeta» y sin ventana emergente. Anota qué ocurre y si hay que pedir al usuario que permita la app.
- [ ] Con un ajuste guardado de una versión anterior (`ajustes.json` con `CarpetaDeFirmados` igual a `Documentos\Firmados` o a `%APPDATA%\FIRMATH\Firmados`), la app usa `C:\Users\<usuario>\FIRMATH\Firmados`. Una carpeta que el usuario eligió se mantiene. Los firmados ya hechos no se mueven.

## 10. Android

- [ ] Compartir → FIRMATH desde otra app (gestor de archivos, correo, WhatsApp) con un PDF: abre la app y lleva a Colocar (o a Importar si falta certificado).
- [ ] Compartir → FIRMATH con un `.p12` o `.pfx`: lleva a importar el certificado.
- [ ] Colocar: pellizcar para ampliar la página y arrastrar la firma con el dedo funcionan; las esquinas cambian el tamaño.
- [ ] Crear mi firma: Fotografiar mi firma con la cámara (permiso incluido) y Elegir de la galería.
- [ ] Reabrir un reciente después de reiniciar el teléfono: sigue en la lista y se abre; si el archivo ya no existe, sale «Ya no encontramos este archivo.» en la pantalla.
- [ ] El icono adaptativo se ve bien con las distintas máscaras del lanzador (círculo, cuadrado redondeado) y en tema monocromo si el teléfono lo ofrece.
- [ ] El firmado queda en Archivos > FIRMATH > Firmados y Compartir lo envía.
- [ ] Verificar y Ajustes funcionan sin conexión.

**Temas (Android)**

- [ ] **Los tres temas.** En Ajustes, la sección «Tema» tiene «Claro», «Oscuro» y «Sistema». Cada uno se ve al momento en todas las pantallas y en la barra de secciones.
- [ ] **Barras del sistema.** Con Claro, la barra de estado y la de navegación son del color de Papel con iconos oscuros; con Oscuro, del color de Papel nocturno con iconos claros. Los iconos se leen en los dos.
- [ ] **El tema se guarda.** Elige Oscuro, cierra la app del todo (desde recientes) y ábrela: arranca en Oscuro, sin un fotograma claro.
- [ ] **«Sistema» en vivo.** Con «Sistema» elegido y la app abierta, activa el modo noche del teléfono: la app pasa a Oscuro sola, con sus barras. Desactívalo: vuelve a Claro.
- [ ] **Claro y Oscuro no siguen al teléfono.** Con Claro elegido, activa el modo noche: la app sigue en Claro. Con Oscuro elegido, desactívalo: la app sigue en Oscuro.
- [ ] **Pantalla de inicio.** Con el teléfono en modo noche, la pantalla de inicio sale oscura al abrir la app, aunque el tema elegido sea Claro. Con el teléfono en modo claro sale en Papel.
- [ ] **Papel real en Oscuro.** Con Oscuro elegido: la hoja de Colocar se ve clara, con su recuadro de colocación distinguible sobre ella; la vista previa de «Tu firma» y el lienzo de Crear mi firma se ven claros, con la tinta oscura; la hoja de Firmado se ve clara, con su firma y su sello. En Crear mi firma, en la opción Escribir, las tres tarjetas de letra se ven claras con su letra oscura; en Bienvenida, la hoja del dibujo se ve clara, con su firma y su sello.
- [ ] **Radios del tema legibles.** En Ajustes, en Claro y en Oscuro, cada opción de «Tema» tiene su círculo visible y el punto de la opción elegida se ve, con el texto legible. Al cambiar de tema no desaparece ningún círculo.
- [ ] **Lectores de pantalla.** Con TalkBack, la sección se anuncia como «Tema» y cada opción por su nombre: «Claro», «Oscuro», «Sistema».
- [ ] Con TalkBack, cada opción de Tema se anuncia como botón de opción con su nombre y si está marcada, y se elige con doble toque.
- [ ] **Al terminar.** Deja el tema y el modo del teléfono como estaban.

## 11. Textos

- [ ] Recorrer cada pantalla comparando con los diseños (ver la lista de textos pendientes de aprobación en el informe del ticket 22).
- [ ] «llave privada», «hash» y «PKCS» solo aparecen en Detalles técnicos.
- [ ] No existe «Firmar desde Compartir» en ninguna pantalla.

## 12. Windows: abrir un certificado con FIRMATH

- [ ] Clic derecho sobre un `.p12` → «Abrir con»: FIRMATH aparece en la lista. Lo mismo con un `.pfx`.
- [ ] Tras instalar, FIRMATH no es la aplicación predeterminada de `.p12` ni de `.pfx`: sigue la que estuviera antes.
- [ ] Con la app cerrada, abrir un certificado con FIRMATH muestra Importar con el nombre del archivo y el foco en el campo de la contraseña.
- [ ] Con la app abierta, en cualquier pantalla, abrir un certificado con FIRMATH no abre una segunda ventana: la existente pasa al frente y muestra Importar.
- [ ] Con Importar ya abierta en el paso de elegir archivo (por ejemplo, abierta a mano), abrir un certificado con FIRMATH la sustituye por Importar con ese archivo, pidiendo su contraseña, y el foco queda en el campo de la contraseña.
- [ ] Con los textos legales sin aceptar, el certificado espera en «Antes de empezar»; al aceptar, se abre Importar con ese archivo.
- [ ] «Firmar con FIRMATH» en el menú del Explorador sale solo sobre un PDF, no sobre un `.p12` ni un `.pfx`.
- [ ] «Abrir con» de un PDF se comporta como antes: abre Colocar, o Importar si falta el certificado.

## 13. Windows: temas (Claro, Oscuro y Sistema)

**Aviso:** `winapp ui` mueve el ratón y el teclado. Avisa antes y no uses el equipo durante las tandas.

- [ ] **Cambios con clics reales.** Con la barra lateral visible, haz 120 cambios de tema en 6 tandas de 20, relanzando la app entre tandas. Dentro de cada tanda, repite cinco veces la secuencia Oscuro → Claro → Sistema → Claro, con un clic en cada opción:

   ```powershell
   winapp ui invoke DestinoAjustes -a Firmath.App.WinUI
   winapp ui click "Oscuro" --type RadioButton -a Firmath.App.WinUI
   ```

   Tras cada clic, la app sigue abierta y `ajustes.json` (en `%LOCALAPPDATA%\Packages\<paquete>\LocalState\` si la app va empaquetada, o en `%LOCALAPPDATA%\FIRMATH\` si no) guarda el tema del clic. Esperado: 0 cierres.
- [ ] **«Sistema» en vivo.** Con «Sistema» elegido y la app abierta, cambia el modo de Windows de claro a oscuro y de oscuro a claro: en Configuración → Personalización → Colores, «Elige tu modo»; o con el valor `AppsUseLightTheme` de `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`. La ventana, el Mica, la barra de título y la barra lateral cambian solos en unos segundos, en los dos sentidos.
- [ ] **Claro y Oscuro no siguen a Windows.** Con cada uno elegido, cambia el modo de Windows. La app no cambia.
- [ ] **Arranque sin destello.** Con Oscuro guardado, cierra y abre la app con Windows en oscuro y con Windows en claro. La ventana aparece ya oscura, sin ningún fotograma claro.
- [ ] **La opción elegida se lee.** Tras hacer clic en cada opción y apartar el ratón, la opción elegida conserva su relleno y su texto se lee, en Claro y en Oscuro.
- [ ] **Borde de la opción elegida en Crear firma.** En Crear firma, con la pestaña Escribir, elige una tarjeta de estilo de letra, aparta el ratón y comprueba que la elegida conserva su borde de 2 px en tinta, en Claro y en Oscuro (#62).
- [ ] **Papel real en Oscuro.** Con Oscuro elegido, la hoja de Colocar y la de Firmado se ven claras, con su recuadro de colocación y su firma distinguibles; la vista previa de «Tu firma» y el lienzo de Crear mi firma se ven claros, con la tinta oscura.
- [ ] **Ventana en Oscuro.** Con Oscuro elegido, la barra de título, el Mica (en Windows 10, el fondo liso) y la barra lateral son oscuros; los menús y los diálogos del sistema también.
- [ ] **Teclado y lector de pantalla.** Con Tab o las flechas se llega a cada opción de «Tema»; el Narrador la anuncia por su nombre («Claro», «Oscuro», «Sistema») y dice cuál está elegida. Espacio la elige.
- [ ] **Los tooltips siguen al tema elegido.** Por ejemplo, el del enlace de ATHENDAT al pie de Ajustes, con Claro elegido y Windows en oscuro.
- [ ] **Al terminar.** Deja el modo de Windows y el tema de la app como estaban.

## Pendientes externos (fuera de esta fase)

Se anotan aquí; no bloquean la fase 1.

- [ ] Certificados intermedios oficiales de Softel, Tecnomática, Segurmática y DATYS (y su raíz): obtenerlos, con sus huellas, y decidir quién los mantiene.
- [ ] Una TSA (servicio de sellado de tiempo) cubana: hoy el sello es opcional y la dirección la pone el usuario.
- [ ] OCSP y listas de revocación (CRL) de las autoridades cubanas: comprobar que existen, que responden y desde dónde.
- [ ] PDF/A y PAdES B-LT (validación a largo plazo): fuera del alcance de la fase 1.
