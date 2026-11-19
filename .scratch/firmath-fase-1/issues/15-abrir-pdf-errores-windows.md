# 15: Errores al abrir un PDF en Windows

**What to build:** El usuario arrastra un PDF a la Mesa. Si está protegido, FIRMATH le pide la contraseña y le deja firmarlo. Si está dañado, o el archivo no es un PDF, se lo dice en la Mesa con una salida. Si no hay permiso para guardar en la carpeta, Confirmar le ofrece elegir otra. Spec: historias 18, 31 a 33, 55 y 91.

**Blocked by:** 03, 07

**Status:** resolved

- [ ] Zona de arrastre en la Mesa con sus estados: "Arrastra aquí el PDF que quieres firmar" y "Suéltalo para abrirlo".
- [ ] PDF protegido: estado "PDF protegido" en la Mesa con la salida "Escribir contraseña del PDF". La contraseña llega a Colocar, Confirmar y FirmarDocumento.
- [ ] PDF dañado (incluido uno que el motor reparó al abrirlo): "PDF dañado", con la salida "Elegir otro PDF".
- [ ] Archivo que no es PDF: "Conviértelo a PDF y ábrelo aquí".
- [ ] Sin permiso para guardar: "Sin permiso para guardar", con la salida "Elegir carpeta".
- [ ] Todos los errores aparecen en la propia pantalla, con frase, icono más palabra y salida, nunca en diálogos.
- [ ] Prueba S3: cada estado de error y su salida, y el flujo completo con un PDF cifrado.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 78eb20a Fusiona ticket 15: abrir PDF, errores en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
