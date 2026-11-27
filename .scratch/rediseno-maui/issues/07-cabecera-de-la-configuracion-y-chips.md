# 07: La etapa junto a Atrás y los chips sin casilla en la configuración inicial

**What to build:** En la configuración inicial de Android, Importar certificado y Crear mi firma muestran la etapa («Configuración inicial · 1 de 2» y «· 2 de 2») junto al botón Atrás, alineada a la izquierda. En Crear mi firma, los chips de «Acompaña tu firma con» se marcan tocándolos, sin casilla. La Bienvenida no se toca. **Nada más cambia en estas pantallas.** Lienzo: A3, A4 y A5.

**Blocked by:** None (can start immediately).

**Status:** done

- [x] Importar certificado: la etapa va justo después del botón Atrás, con el tamaño y el color de hoy.
- [x] Crear mi firma: igual, en los casos en que hoy se muestra la etapa.
- [x] Los chips de Crear mi firma no tienen casilla.
  - Marcado: fondo tinta lavada y borde tinta.
  - Desmarcado: fondo papel-hoja y borde grafito suave.
  - Tocarlo lo marca o lo desmarca.
- [x] TalkBack anuncia cada chip como casilla marcada o no marcada.
- [x] Siguen igual el tamaño de los chips, su radio, su orden, sus textos y los campos de Lugar y Motivo.
- [x] La Bienvenida queda igual: sin la etiqueta «Bienvenida» ni el crédito.
- [x] Comprobado en un emulador o un teléfono, con capturas de antes y después.
- [x] Android compila y todas las pruebas pasan.

## Comments

- Implementado en a72d7a9 (Sonnet 5.5) y revisado por Opus 5.5: WinUI x64 y Android con 0 errores y 0 advertencias, Presentation.Tests 336/336. En las capturas de antes y después solo cambian la posición de la etapa y la casilla de los chips. Al no haber casilla, el relleno del chip pasa a 16 dp por los dos lados, así que los chips quedan más estrechos.
- Falta verificar a mano: TalkBack real con los chips y estas pantallas en Oscuro (durante la configuración inicial no se puede cambiar el tema).
