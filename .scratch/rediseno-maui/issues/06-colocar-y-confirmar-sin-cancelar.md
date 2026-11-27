# 06: Colocar y Confirmar sin «Cancelar», y saltos a la primera y la última página

**What to build:** En el flujo de firma de Android, Colocar y Confirmar dejan de tener «Cancelar», porque Atrás ya permite salir. En Colocar, junto a «anterior» y «siguiente», hay dos botones nuevos para ir a la primera y a la última página. Cada uno se desactiva cuando ya se está en esa página. **Nada más cambia en estas dos pantallas:** ni estilos, ni espaciados, ni textos, ni estructura. Lienzo: A7 y A8.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] Colocar ya no tiene «Cancelar». El resto de la cabecera (Atrás, el documento y la etapa) queda igual.
- [x] Confirmar ya no tiene «Cancelar». El resto de la cabecera queda igual.
- [x] Colocar muestra, en este orden: primera, anterior, «Página N de M», siguiente, última. Los botones nuevos tienen el mismo estilo y tamaño que los actuales, con un icono de barra y flecha.
- [x] El botón de primera página se desactiva en la primera página, y el de última en la última.
- [x] TalkBack anuncia los botones nuevos como «Primera página» y «Última página».
- [x] En Windows no aparece nada nuevo.
- [x] Pruebas en Presentation de ir a la primera y a la última página, y de cuándo se puede.
- [x] Comprobado en un emulador o un teléfono, con capturas de antes y después que muestren que solo cambió lo indicado.
- [x] Windows x64 compila con 0 errores y 0 advertencias, Android compila y todas las pruebas pasan.

## Comments

- Implementado en d188356 (Sonnet 5.5) y revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Windows.Common.Tests 30/30 y Presentation.Tests 336/336. Las capturas de antes y después muestran que solo cambió «Cancelar» y la paginación. Los iconos son los del lienzo A7. Se retiró `ConfirmarViewModel.CancelarCommand`, que no usaba ninguna app; el de Colocar se queda porque lo usa WinUI.
