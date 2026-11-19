# 10: Revocación y sello de tiempo en la interfaz de Windows

**What to build:** Con conexión, el usuario ve en Verificar si los certificados están revocados, y puede pulsar "Comprobar de nuevo" en las firmas No comprobadas. Al firmar con el sello de tiempo activado, Firmado le avisa si no se pudo obtener el sello. Spec: historias 59, 60, 70, 72 y 76.

**Blocked by:** 04, 08, 09

**Status:** resolved

- [ ] Se registran las implementaciones reales de `IRevocationChecker` e `ITimestampClient` del ticket 04, gobernadas por los ajustes.
- [ ] Verificar: "Comprobar de nuevo" en las firmas No comprobadas. "Certificado de {autoridad} · comprobado en línea hoy, {hora}" cuando sí se comprobó. Los niveles B-T y la "hora garantizada" en Detalles técnicos.
- [ ] Firmado muestra, con icono y en ámbar, "Firmado sin sello de tiempo: la hora es la de tu equipo." cuando la TSA falló. No aparece si el sello está apagado o no hay dirección.
- [ ] Pruebas S3, con servicios simulados: "Comprobar de nuevo" pasa de No comprobada a Válida; aparece el aviso de Firmado sin sello; sin dirección no hay aviso.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 6121f5b Fusiona ticket 10: revocación y sello de tiempo en la interfaz. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
