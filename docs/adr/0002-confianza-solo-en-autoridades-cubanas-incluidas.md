# Confianza solo en las autoridades cubanas incluidas

Verificar confía únicamente en los certificados que FIRMATH lleva dentro: la raíz nacional y los intermedios de XETID, que es la única autoridad comprobada hasta ahora. Softel, Tecnomática, Segurmática y DATYS están pendientes de comprobar y no se incluyen. Son los mismos en móvil y en Windows, y no se usa el almacén de certificados del sistema operativo. Una firma de cualquier otra raíz queda como «No comprobada», nunca como «Válida». La única ancla es la raíz nacional autofirmada «Autoridad de Certificación Servicio Central Cifrado». Las autoridades de XETID cuelgan de ella y se incluyen solo como intermedios.

Lo decidimos así porque la demo, que confiaba en todo el almacén de Windows, daba resultados distintos según el equipo, y porque en móvil no hay un almacén equivalente.

> **Nota (2026-12-02, #22):** el texto de arriba se corrigió ese día. Antes afirmaba que las cinco autoridades estaban incluidas, y solo XETID lo está, con su cadena bajo la raíz nacional. La decisión no cambia: solo se confía en las anclas que FIRMATH lleva dentro, igual en móvil y en Windows, y sin el almacén del sistema. Añadir una autoridad más es un ticket aparte, con sus certificados y una prueba de verificación.
