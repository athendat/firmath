# 12: Crear mi firma y primera vez en Windows

**What to build:** La primera vez, el usuario ve la Bienvenida, importa su certificado ("1 de 2") y crea su apariencia ("2 de 2") dibujando, escribiendo o con una imagen, con la vista previa y los datos que la acompañan. Después llega a la Mesa. Desde Ajustes, "Editar mi firma" vuelve a esta pantalla. Spec: historias 1 a 3, 10 a 16 y 89.

**Blocked by:** 07

**Status:** resolved

- [ ] CrearApariencia en Core guarda el trazo, o el texto con su estilo, o la imagen, más las opciones (nombre, fecha y hora, lugar, motivo y logo) y el logo.
- [ ] `IAppearanceRenderer` en Presentation, implementado en WinUI, genera un PNG transparente a 300 ppp con el trazo o el texto en tinta y las líneas de datos.
- [ ] La pantalla Crear mi firma en WinUI tiene las pestañas Dibujar, Escribir e Imagen, lienzo con "Borrar", las tres letras manuscritas, el aviso "Una imagen no es una firma digital…", la vista previa y "Acompaña tu firma con", con los textos del diseño.
- [ ] La Bienvenida aparece solo si no hay ningún certificado recordado ni apariencia guardada.
- [ ] Al dibujar, el trazo aparece con su animación en `dur-trazo`, salvo que el sistema pida reducir movimiento.
- [ ] Pruebas:
  - S1: guardar y recuperar la apariencia.
  - S3: Bienvenida solo la primera vez, el flujo Bienvenida → Importar → Crear → Mesa y las líneas de la vista previa según las opciones.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 6389181 Fusiona ticket 12: crear mi firma y primera vez en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
