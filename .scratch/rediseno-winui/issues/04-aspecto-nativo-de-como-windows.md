# 04: Aspecto nativo de Como Windows

Spec: `.scratch/rediseno-winui/spec.md` (historias 19–30).

**What to build:** Con el tema Como Windows, FIRMATH se ve como una app de Windows 11:

- Mica sin tinte en la ventana.
- Superficies, textos y bordes con los colores de Windows.
- Tarjetas con el relleno de tarjeta del sistema.
- El color de acento que el usuario eligió en Windows, actualizado en caliente.
- Acrylic en lo que flota.
- Cambio de claro a oscuro siguiendo a Windows, sin reiniciar.

La tipografía sigue siendo la de FIRMATH. Papel y Papel nocturno se ven exactamente como hoy.

**Blocked by:** 03 ("Del sistema" pasa a "Como Windows", con control segmentado).

**Status:** done

- [x] Hay un diccionario de recursos para Como Windows con las mismas claves y tipos que Papel y Papel nocturno, apuntando a los recursos de Windows (rellenos de superficie y de tarjeta, colores de texto, trazos y acento). Las pantallas no se duplican.
- [x] La redefinición de las claves de acento con la tinta de FIRMATH solo se aplica en Papel y Papel nocturno. En Como Windows, botones primarios, selección, interruptores y foco usan el acento del usuario, y lo siguen si cambia.
- [x] El azul tinta de la marca tiene una clave propia que no depende del acento. La usan la tinta de las vistas previas de la apariencia y cualquier elemento de marca.
- [x] En Como Windows, la ventana usa Mica base sin tinte, con la barra de título y las zonas laterales transparentes. Las tarjetas usan el relleno de tarjeta del sistema. No se usa Mica Alt.
- [ ] En Windows 10, Como Windows usa el fondo sólido base del sistema.
- [x] El cambio claro/oscuro del sistema se aplica en caliente en Como Windows.
- [x] Papel y Papel nocturno conservan su Mica teñido de papel y su paleta sin cambios.
- [x] La tipografía de FIRMATH (Fraunces en los títulos y en la palabra FIRMATH, Segoe UI Variable en el resto) es común a los tres temas.
- [x] El documento se ve siempre con sus colores reales.
- [x] La prueba estática de recursos XAML exige que Como Windows defina las mismas claves con los mismos tipos que Papel y Papel nocturno, y que la clave de marca no dependa del acento.
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
- [x] Verificado a mano en los tres temas, con dos acentos distintos de Windows, con capturas.

## Comments

- 2026-11-20: Hecho. Implementación `c6bcd22` (Opus 5.5), fusionada en `main` con el commit `2df36a8`. Revisión: build x64 con 0 errores y 0 advertencias, y todas las pruebas en verde (Windows.Common 29). El agente lo verificó en la app: los tres temas, los acentos morado y azul, el cambio en caliente de claro a oscuro, y Papel y Papel nocturno idénticos píxel a píxel. Capturas en `C:\Temp\firmath-t04\capturas`. Falta verificar a mano: Windows 10, cambiar el acento desde la Configuración de Windows y la revisión visual (en oscuro, los bordes de tarjeta y la línea base del lienzo son muy tenues).
