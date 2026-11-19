# 07: Windows, firmar invisible de principio a fin

**What to build:** En Windows, el usuario importa su `.p12` sin recordarlo, abre un PDF desde la Mesa, va a Confirmar, escribe la contraseña y obtiene un firmado con firma invisible. Firmado le confirma que su original sigue igual. Es el primer camino que se puede probar a mano en la app. Spec: historias 4, 6, 7, 18, 48 a 53, 57, 61 a 63 y 66.

**Blocked by:** 02, 06

**Status:** resolved

- [ ] ViewModels en Presentation para Importar certificado, Mesa, Confirmar y Firmado, sobre los casos de uso del ticket 02. Los textos van en .resx, exactamente como en el diseño de Windows.
- [ ] `IFilePicker` e `IDispatcher` en WinUI.
- [ ] Pantallas en WinUI:
  - Importar certificado: zona de arrastre o elegir archivo, contraseña con su error en pantalla y la tarjeta "Certificado listo";
  - Mesa: botón para elegir el PDF;
  - Confirmar: "Paso 3 de 3", contraseña, "Guardar como" propuesto en Documentos\Firmados con "_firmado", y "Firmando…";
  - Firmado: "Firmado.", "Guardamos una copia nueva; tu original sigue igual.", "Abrir PDF", "Mostrar en la carpeta" y "Firmar otro", con la animación de secado y sello.
- [ ] Desde Firmado, "Firmar otro" vuelve a la Mesa y Atrás no regresa a Confirmar.
- [ ] Prueba S3: el flujo Importar → Mesa → Confirmar → Firmado, con contraseña incorrecta, Continuar activo o no, y "Firmando…".
- [ ] Comprobación manual: firmar un PDF real desde la app.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: e43c49c Fusiona ticket 07: Windows, firmar invisible. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
