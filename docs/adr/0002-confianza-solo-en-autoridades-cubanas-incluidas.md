# Confianza solo en las autoridades cubanas incluidas

Verificar confía únicamente en los certificados raíz e intermedios de las autoridades cubanas (Softel, Tecnomática, Segurmática, XETID y DATYS) que FIRMATH lleva dentro. Son los mismos en móvil y en Windows, y no se usa el almacén de certificados del sistema operativo. Una firma de cualquier otra raíz queda como «No comprobada», nunca como «Válida». La única ancla es la raíz nacional autofirmada «Autoridad de Certificación Servicio Central Cifrado». Las autoridades de XETID cuelgan de ella y se incluyen solo como intermedios.

Lo decidimos así porque la demo, que confiaba en todo el almacén de Windows, daba resultados distintos según el equipo, y porque en móvil no hay un almacén equivalente.
