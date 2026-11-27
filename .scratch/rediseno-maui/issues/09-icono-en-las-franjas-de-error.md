# 09: Las franjas de error de Android distinguen avisos y errores con un icono

**What to build:** En Android, cada franja de error lleva un icono a la izquierda: ✕ en un círculo en lacre para los errores, y ⚠ en un triángulo en ámbar para los avisos. Así se distinguen sin depender del color. Se cambia una sola vez, en una franja compartida que usan todas las pantallas. Fuera de la franja, esas pantallas no cambian. Lienzo: A13 y A8.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] La franja de error es un componente compartido. Dibuja el icono según la gravedad y conserva el borde, el radio 6, el relleno 12, el título, la frase y el botón de salida de hoy.
- [x] La usan todas las franjas de Android: Colocar, Confirmar, Verificar, Importar certificado, Crear mi firma, Mis certificados y Ajustes.
- [x] El aviso rojo de contraseña incorrecta bajo el campo, en Importar certificado y en Confirmar, se queda como está, sin franja.
- [x] TalkBack no lee el icono: la gravedad la da el título.
- [x] Windows no cambia, porque sus franjas nativas ya llevan icono.
- [x] Comprobado en un emulador o un teléfono con un error y un aviso, en los dos temas.
- [x] Android compila y todas las pruebas pasan.

## Comments

- Implementado en 988f962 (Sonnet 5.5) y revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Presentation.Tests 336/336. `Controles/FranjaDeError` conserva el borde, el relleno, los espaciados y el color de la palabra que tenía cada pantalla, y añade el icono. Comprobado en el emulador, en los dos temas, en la Mesa (error y aviso) y en Verificar (error).
- Falta verificar a mano: las franjas de Confirmar, Importar certificado, Crear mi firma, Mis certificados, Ajustes y Colocar, y la de la Mesa con el campo de contraseña.
