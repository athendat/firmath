# 09: Errores con botón de salida

Spec: `.scratch/rediseno-winui/spec.md` (historias 62–70). Textos: hoja "Estados de error" del diseño.

**What to build:** Cada error aparece en la pantalla donde ocurre, como InfoBar del sistema, con un título corto, una frase y un botón que saca al usuario del problema. Los avisos se distinguen de los errores por el color y el icono.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] Cada estado tiene título, frase y botón de salida con los textos de la hoja:
  - Contraseña incorrecta: "Volver a escribirla".
  - Certificado vencido o revocado: "Elegir otro certificado".
  - PDF protegido: "Escribir contraseña del PDF".
  - PDF dañado: "Elegir otro PDF".
  - Sin permiso para guardar: "Elegir carpeta".
  - No comprobada: "Comprobar de nuevo".
- [x] El botón ejecuta su acción de salida: enfocar la contraseña, elegir otro certificado, pedir la contraseña del PDF, elegir otro PDF, elegir carpeta o volver a comprobar.
- [x] "PDF protegido" y "No comprobada" son avisos; el resto son errores, con la severidad actual.
- [x] Ningún error se muestra en una ventana emergente.
- [x] Pruebas en Presentation, partiendo de las pruebas de estados de error: título, frase y acción de cada estado.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.

## Comments

- Fusionado en main con 42e80aa (commit 367a302). Revisión Opus: build x64 0/0, pruebas en verde (Presentation 303).
