# 06: Tarjeta del certificado al pie de la barra

Spec: `.scratch/rediseno-winui/spec.md` (historias 36–39, 57).

**What to build:** Al pie de la barra lateral, una tarjeta muestra el certificado predeterminado: su titular y hasta cuándo está vigente. Avisa si vence pronto, como hoy lo hace la píldora de la Mesa, y lleva a Mis certificados. Sin certificado predeterminado, invita a importar uno. La píldora de la Mesa desaparece.

**Blocked by:** 05 (Barra lateral con los cuatro destinos).

**Status:** ready-for-agent

- [x] La tarjeta muestra el titular y "Vigente hasta …" del certificado predeterminado, y se actualiza si cambia el predeterminado.
- [x] Si el certificado vence pronto, la tarjeta lo avisa con icono y palabra, reutilizando la lógica de la píldora actual.
- [x] Sin certificado predeterminado, la tarjeta invita a importar uno y lleva a Importar certificado.
- [x] Pulsar la tarjeta lleva a Mis certificados.
- [x] La píldora del certificado desaparece de la Mesa.
- [x] Pruebas en Presentation para los tres estados (vigente, vence pronto, sin certificado), partiendo de las pruebas de "mi certificado en la Mesa".
- [x] Build x64 sin errores ni advertencias, y todas las pruebas pasan.
