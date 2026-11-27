# Instrucciones para `/implement-spec .scratch/rediseno-maui`

Rediseño de las pantallas de Android (MAUI), etapa 2. La etapa 1 (Windows) está publicada en la 0.2.0.

## Fuentes que el revisor y cada agente deben leer

- **Spec:** `.scratch/rediseno-maui/spec.md`.
- **Tickets:** `.scratch/rediseno-maui/issues/01-…10-…md`. Cada uno trae sus criterios de aceptación y su «Blocked by».
- **Decisiones y su historia:** `.scratch/rediseno-maui/preparacion.md`. Si algo choca con el spec, manda lo último que diga `preparacion.md`.
- **ADR:** 0005 (barra inferior en Android) y 0004 (barra lateral en Windows), además de las 0001–0003.
- **Glosario:** `GLOSSARY.md`, sección Interfaz: Tema, Papel, Papel nocturno, Como Windows, Del sistema, Sección y Mesa. Papel y Papel nocturno se muestran como «Claro» y «Oscuro».
- **Diseño de referencia:** las filas «Android · …» del lienzo «FIRMATH — Pantallas» (https://claude.ai/artifact/Vvkowhq6tFrJzN9916CvyG), pantallas A2 a A13. Se lee con la herramienta Artifact: `read` con `paths` `project/Android<Pantalla>.dc.html`, por ejemplo `project/AndroidMesa.dc.html`. A13 resume las franjas de error.

## Regla que manda sobre todo

Bienvenida, Importar certificado, Crear mi firma, Colocar, Confirmar, Firmado, Verificar, Mis certificados y Ajustes **no se rediseñan**. Solo llevan los ajustes de su ticket. No se cambian estilos, colores, tamaños, espaciados, textos ni estructura fuera de eso. El prompt de cada implementador lo dice de forma explícita, y el revisor rechaza cualquier cambio de más en esas pantallas.

## Modelos y orden

Los agentes van **uno a uno, en este orden**, cada uno en su propio worktree. No se lanza el siguiente hasta que el anterior esté revisado y fusionado.

| Orden | Ticket | Modelo |
|---|---|---|
| 1 | 01 El tercer tema conserva la elección del usuario con su nombre correcto | Sonnet 5.5 |
| 2 | 02 Cada app decide las medidas de su Mesa | Sonnet 5.5 |
| 3 | 03 Navegar por secciones con la barra inferior en Android | Opus 5.5 |
| 4 | 04 Riel lateral en pantallas anchas y barra oculta con el teclado | Sonnet 5.5 |
| 5 | 05 La Mesa nueva de Android | Opus 5.5 |
| 6 | 06 Colocar y Confirmar sin «Cancelar», y saltos a la primera y la última página | Sonnet 5.5 |
| 7 | 07 La etapa junto a Atrás y los chips sin casilla en la configuración inicial | Sonnet 5.5 |
| 8 | 08 El pie de Ajustes muestra la versión real y el crédito de Athendat | Haiku 5.5 |
| 9 | 09 Las franjas de error de Android distinguen avisos y errores con un icono | Sonnet 5.5 |
| 10 | 10 Arranque de Android con pantalla propia y crédito de ATHENDAT | Opus 5.5 |

Ningún ticket que cree interfaz nueva va en Haiku. El 08 solo cambia un texto y reutiliza el isotipo que ya existe.

## Ciclo por ticket

1. **Lanzar el implementador** con el modelo de la tabla, `isolation: worktree` y partiendo de `main` actualizado. Su prompt incluye:
   - la ruta del ticket, del spec y de `preparacion.md`;
   - las ADR, el glosario y la pantalla del lienzo que toca;
   - la regla de las pantallas que se conservan;
   - «Commit en la rama del worktree, sin push ni merge»;
   - las líneas de atribución del commit.
2. **Revisar (Opus, sesión principal):**
   - Leer el diff completo y contrastarlo con cada criterio del ticket, con el spec, con `preparacion.md`, con las ADR y con el glosario.
   - Comprobar que no hay cambios de más en las pantallas que se conservan.
   - Compilar Windows: `dotnet build src/Firmath.App.WinUI/Firmath.App.WinUI.csproj -p:Platform=x64`, con 0 errores y 0 advertencias.
   - Compilar Android: `dotnet build src/Firmath.App.Maui -f net11.0-android`, con 0 errores.
   - Ejecutar cada `tests/*/*.Tests.csproj`: tienen que pasar enteros.
3. **Corregir si hace falta:** si algo falla, falta o no coincide, lanzar un agente de corrección en **Haiku 5.5** en el mismo worktree, con cada detalle que hay que corregir, y volver a revisar. Si una corrección de Haiku falla la revisión dos veces, preguntar al usuario antes de pasar a otro modelo.
4. **Fusionar** en `main` con `--no-ff`, y solo lo que pasa la revisión. Marcar el ticket con `Status: done` y anotar el commit en `## Comments`. No hacer push salvo que el usuario lo pida.
5. Pasar al siguiente ticket.
6. **Al terminar todos los tickets:** `code-review` de toda la etapa. Las correcciones de esa revisión final las hace **Opus 5.5**, no Haiku.

## Avisos para los agentes

- **Comprobar en Android:** con un teléfono o un emulador conectado, `dotnet build src/Firmath.App.Maui -f net11.0-android -c Debug -t:Run`. En teléfonos Xiaomi (MIUI) hay que activar «Instalar mediante USB». El agente que cambia la interfaz abre la app, la recorre y comprueba el cambio a la vista, en los dos temas.
- **Capturas:** en las pantallas que se conservan, el agente guarda capturas de antes y después fuera del repo, para que el revisor vea que solo cambió lo indicado.
- **Si no hay teléfono ni emulador:** el agente lo dice en su informe y el revisor lo anota como «falta verificar a mano». No se inventa una verificación.
- **Windows:** los tickets 01, 02, 03 y 08 también tocan WinUI. Si hace falta verlo, el despliegue está en el README («Desplegar para probar en Windows»), y las capturas se hacen solo de la ventana de FIRMATH.
- **Certificado personal:** no se usa nunca el `.p12` personal de Descargas, ni en el repo ni en las pruebas.
- **Ventanas emergentes:** el repo prohíbe mostrar errores en ventanas emergentes, y una prueba lo comprueba.
- **Valores por defecto de los ajustes:** ya son los acordados (tema claro, recordar colocación activado, comprobar en línea desactivado y sello de tiempo activado). No se tocan.
