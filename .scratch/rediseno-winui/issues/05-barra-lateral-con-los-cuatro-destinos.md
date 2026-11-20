# 05: Barra lateral con los cuatro destinos

Spec: `.scratch/rediseno-winui/spec.md` (historias 34–35, 40–49). ADR 0004.

**What to build:** La ventana principal tiene una barra lateral con Firmar, Verificar, Mis certificados y Ajustes, cada uno con su icono. Marca la sección actual y lleva a cualquiera con un clic. Cambiar de sección no acumula pantallas detrás. La barra se oculta durante la configuración inicial (Bienvenida, Importar certificado, Crear mi firma) y el flujo de firma (Colocar, Confirmar, Firmado), y en ventanas estrechas se compacta a solo iconos.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

- [ ] La navegación de Presentation distingue los destinos de primer nivel (Mesa, Verificar, Mis certificados, Ajustes) de las demás pantallas. Elegir un destino de primer nivel reemplaza la pila por ese destino.
- [ ] El estado de navegación expone si la barra lateral debe verse (solo en destinos de primer nivel) y cuál es el destino actual.
- [ ] La ventana principal usa el panel de navegación lateral nativo de WinUI, a la izquierda y debajo de la barra de título propia, con los cuatro destinos y sus iconos. Marca el destino actual y pasa a modo compacto en ventanas estrechas.
- [ ] La barra se oculta en Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar y Firmado, incluido el arranque con un PDF desde "Firmar con FIRMATH".
- [ ] "Firmar otro" en Firmado vuelve a la Mesa con la barra visible.
- [ ] Desaparecen "Volver a la Mesa" en Ajustes, Verificar y Mis certificados, y el engranaje de la Mesa. Las pantallas de flujo conservan "Atrás" y "Cancelar".
- [ ] La barra se recorre con Tab y las flechas y se anuncia como navegación de secciones.
- [ ] Pruebas de navegación en Presentation: reemplazo de pila, visibilidad de la barra en cada pantalla, destino actual y arranque desde el Explorador.
- [ ] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
