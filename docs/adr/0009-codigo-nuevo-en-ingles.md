# Código nuevo en inglés, comentarios en español

Hasta ahora el código de FIRMATH usa identificadores en español (`AjustesDeUsuario`, `VerificarViewModel`, nombres de pruebas como frases en español), al contrario de la convención general del equipo. Desde el 2026-12-06, por decisión del dueño:

- **Todo el código nuevo se escribe en inglés**: nombres de ficheros y carpetas, identificadores (clases, tipos, miembros, variables, parámetros, enums y sus valores), nombres de pruebas, claves de recursos (`Textos.resx`), claves de configuración, nombres de eventos y códigos de error.
- **En español solo**: los comentarios del código y la documentación XML (`/// <summary>`).
- Los textos que ve el usuario (los valores de `Textos.resx`, la UI) siguen en español, que es el idioma del producto.
- Cuando un término del [glosario](../../GLOSSARY.md) está en español, el código usa su traducción al inglés y el comentario puede citar el término en español.

«Código nuevo» incluye los miembros nuevos de una clase que todavía está en español: por ejemplo, una propiedad nueva en `VerificarViewModel` se llama `DropZoneTitle`, no `ZonaTitulo`. No se renombra código existente de paso: un cambio que toca una clase en español no traduce sus otros miembros.

## Consecuencias

- Durante un tiempo convivirán los dos idiomas, a veces en la misma clase. Es el precio de no mezclar una migración con cada cambio.
- **Mejora conocida MC-2: migrar al inglés los identificadores existentes en español.** Queda fuera de la 1.0. Conviene hacerla por proyecto (`Firmath.Core`, `Firmath.Presentation`, las apps, las pruebas), en cambios que solo renombren, para que la revisión sea mecánica. Las claves de `Textos.resx` y los nombres que lee el código nativo (`FirmarConFirmath.cpp`, el manifiesto) se migran con cuidado, porque un nombre que no coincide no falla al compilar.
- Los encargos a subagentes deben decir explícitamente esta regla, porque el código vecino en español invita a seguir en español.
