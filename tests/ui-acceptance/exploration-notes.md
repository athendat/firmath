# Notas de la exploración en vivo

Tarea 3 del plan `docs/superpowers/plans/2026-12-02-ui-acceptance-test.md`. Exploración del 2026-12-02 sobre la compilación Debug de `main` (0.2.1), en Windows 11 Home con escala del 125 %, manejada con `winapp ui` 0.8.0 y el módulo `tools/ui-acceptance`.

## Cómo se maneja la app de Windows

- **Proceso:** `Firmath.App.WinUI`. Para apuntar a la app hay que usar `-a Firmath.App.WinUI`; con `-a FIRMATH` la coincidencia es parcial y ambigua.
- **Abrir un archivo sin el selector del sistema:** se lanza la app con `--firmar "<ruta>"`. La entrada única (`RecibirArchivo`) decide qué hacer según el contenido: un PDF va a Colocar y un `.p12` va a Importar. La activación llega a la instancia que ya está abierta.
  - En desarrollo: `winapp run <carpeta de salida> --detach --no-build -- --firmar "<ruta>"`.
  - En la app instalada: falta un `Start-FirmathWindows -Arguments`, que se escribirá en la tarea 9 con `IApplicationActivationManager`.
- **Colocar la firma:** la página es un `Image` sin nombre. Solo se coloca con `winapp ui click <selector>`, que mueve el ratón de verdad. Es el único paso que no funciona del todo en segundo plano.
- **Contraseña:** `set-value` funciona sobre `CampoContrasena` (en Importar y en Confirmar).
- **Selector de archivos del sistema** (diálogo «Open», `#32770`): aparece en `list-windows` como ventana propia del proceso, pero no se pudo manejar con `-w <hwnd>` y se cerró solo. Se evita: para verificar se entra por «Ver sus firmas» de los firmados recientes, o con `--firmar`.
- **Capturas:** `winapp ui screenshot` 0.8.0 falla siempre. El módulo recurre a PrintWindow, que captura la ventana aunque esté detrás de otras; con la ventana minimizada no hay captura.
- **Cierres de la app:** el proceso desaparece. La causa queda en el registro de Aplicación del visor de eventos («Application Error», módulo con errores).

## Pantallas recorridas y controles

| Pantalla | Cómo se llega | Controles con los que hay que actuar (selector actual) |
|---|---|---|
| Mesa | `DestinoFirmar` | «elige un archivo» (selector del sistema), enlace sin nombre a Verificar (`lnk-…`), los recientes (botón «<archivo>, Página n, <fecha>. Ver sus firmas») |
| Colocar | `--firmar <pdf>` | página (`Image` sin nombre, clic), «Quitar firma», casilla de firma invisible (sin nombre), «Cambiar apariencia», «Continuar», «Atrás», «Cancelar», miniaturas «Página n» |
| Confirmar | «Continuar» desde Colocar | «Cambiar», «Elegir otro», `CampoContrasena`, «Guardar como» (Edit), «Atrás», «Firmar documento» |
| Firmado | «Firmar documento» | «Abrir PDF», «Mostrar en la carpeta», «Firmar otro». No hay barra lateral |
| Verificar | `DestinoVerificar` o «Ver sus firmas» | «Abrir otro PDF», «Detalles técnicos» |
| Mis certificados | `DestinoMisCertificados` | «Añadir certificado» (sin nombre accesible), «Usar por defecto», «Quitar» |
| Importar | `--firmar <p12>` | «Elegir otro», `CampoContrasena`, «Abrir certificado», casilla «Recordar…» (sin nombre), «Atrás», «Continuar» |
| Ajustes | `DestinoAjustes` | «Cambiar» (carpeta), sufijo (Edit), tema (Claro, Oscuro, Como Windows), tres interruptores «Activado/Desactivado», dirección del sello (Edit), enlaces legales, «Editar mi firma» |

No se recorrieron en esta pasada: Aceptación, Bienvenida y Crear firma (primera ejecución), y los errores de contraseña o de archivo. Se cubren en el catálogo (tarea 8) con datos de una primera ejecución limpia.

## Fallos y observaciones

| # | Pantalla | Qué pasa | Gravedad | Seguimiento |
|---|---|---|---|---|
| 1 | Ajustes | Al pasar a tema «Claro» la app se cierra (`0xc000027b` en `Microsoft.UI.Xaml.dll`, 13:57:03). Se reproduce por automatización. | Alta | #2 |
| 2 | Verificar | Sin documento, la pantalla solo muestra el título. «Abrir otro PDF» queda cortado en el borde derecho de la ventana y no hay un estado vacío que invite a abrir un PDF. | Alta | #30 |
| 3 | Firmado | La ilustración dice «FIRMADO y válido» aunque esa misma firma salga «No comprobada» en Verificar (certificado de una autoridad no reconocida). Promete una validez que la app no ha comprobado. | Media | #31 |
| 4 | Importar | Un certificado recibido desde fuera, con la app ya configurada, se presenta como «Configuración inicial · 1 de 2». | Media | #32 |
| 5 | Importar → Mesa | Tras importar un certificado recibido y pulsar «Continuar», el certificado en uso sigue siendo el anterior. Hay que ir a Mis certificados y pulsar «Usar por defecto». | Media (comportamiento por confirmar) | #32 |
| 6 | Accesibilidad | Controles sin nombre accesible: enlace «¿Recibiste un PDF firmado? Verifícalo» (Mesa), «Añadir certificado» (Mis certificados), casilla de firma invisible (Colocar), casilla «Recordar este certificado» (Importar), página del documento (Colocar). Los interruptores de Ajustes solo se anuncian como «Activado» o «Desactivado», sin decir qué ajuste son. | Media | #33 |
| 7 | Colocar (tema oscuro) | La vista previa de «Tu firma» (tinta azul oscura sobre gris oscuro) apenas se ve. | Baja | #34 |
| 8 | Importar | El texto nombra las cinco autoridades. | — | #22 |
| 9 | Ajustes | Interruptores de revocación en línea. | — | #23 |

## Android

Pendiente. El SM-A165F se desconectó de adb a mitad de la sesión (depuración inalámbrica). Falta averiguar en qué atributo de `uiautomator` publica MAUI el `AutomationId`, y recorrer las mismas pantallas.
