# 10: Arranque de Android con pantalla propia y crédito de ATHENDAT

**What to build:** Al abrir FIRMATH en Android, el splash del sistema muestra el icono sobre fondo papel en lugar de azul tinta. Después aparece una pantalla propia en el tema elegido, con:
- el símbolo de FIRMATH;
- la palabra FIRMATH;
- abajo, discreto, «Desarrollado por ATHENDAT».

Dura al menos 2 s. Si el arranque pasa de 3 s, muestra un indicador pequeño, y si pasa de 30 s, muestra el error en la propia pantalla. Después se funde con la app. Lienzo: A2.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [ ] El splash del sistema usa el color papel y el símbolo de FIRMATH en tinta.
- [ ] La pantalla propia no lleva barra y se ve bien en Papel y en Papel nocturno. Contiene:
  - el símbolo de FIRMATH a 64 dp en tinta;
  - la palabra FIRMATH en Fraunces y tinta;
  - abajo, «Desarrollado por ATHENDAT» en tamaño de nota y grafito suave.
- [ ] Los tiempos (mínimo de 2 s, indicador a los 3 s y error a los 30 s, con el texto de Windows) salen del modelo de arranque compartido de Presentation, ampliado si hace falta, y se prueban allí.
- [ ] El fundido hacia la app (la Mesa, Antes de empezar o la Bienvenida, según el caso) se anima siempre, aunque esté activado «Quitar animaciones», y sin fotogramas negros.
- [ ] Al arrancar con un PDF compartido también se pasa por esta pantalla, y después directo al flujo de firma.
- [ ] Un fallo de arranque se ve en la propia pantalla, nunca en un diálogo.
- [ ] Comprobado en un emulador o un teléfono con Android 12 o posterior, y si es posible también con uno anterior.
- [ ] Android compila y todas las pruebas pasan.
