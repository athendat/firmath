# Comprobación de revocación en línea fuera de la versión 1.0

La spec de la fase 1 daba por activada la comprobación en línea de certificados revocados (OCSP y, si falla, CRL). La versión 1.0 no la entrega: Verificar y Firmar no consultan OCSP ni CRL, y Ajustes no ofrece el ajuste «Comprobar certificados en línea». Mostrar una función que no se entrega confunde al usuario y obliga a describirla en el manual y en el aval, así que la quitamos de la 1.0.

El código sigue en `Firmath.Infrastructure/Revocacion` (`RevocacionEnLinea`), con sus pruebas, pero no se registra en la inyección de dependencias y VerificarDocumento y FirmarDocumento ya no reciben el puerto de revocación. Retomarla será registrarla de nuevo y consultarla a fecha de hoy desde esos dos casos de uso. Un ajuste guardado de una versión anterior con la opción activada no la reactiva: la clave `ComprobarEnLinea` del archivo de ajustes se ignora y desaparece al guardar.

## Consequences

- Sin comprobación de revocación, una firma de una autoridad incluida queda «No comprobada» y no «Válida». Los textos lo explican en lenguaje llano.
- Firmar no bloquea un certificado revocado. Con el ajuste de fábrica apagado ya era así; ahora no hay forma de activar el bloqueo.
- Los textos legales y la política de privacidad describen solo la conexión del sello de tiempo.
- Volver a activarla exige decidir qué pasa al firmar y al verificar si la consulta no responde, y actualizar la política de privacidad y los textos legales.
