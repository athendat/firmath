# 04: Revocación OCSP/CRL y sello de tiempo B-T

**What to build:** Los dos servicios en línea, ambos opcionales y sin interfaz. La revocación permite que Verificar confirme si un certificado fue revocado. El sello de tiempo añade a la firma una hora garantizada (PAdES B-T). Si el servicio de sellado falla, se firma igual en B-B. El documento nunca sale del equipo: solo se envían datos del certificado o una huella. Spec: Infrastructure; historias 59, 60, 70, 72 y 87 a 88.

**Blocked by:** 03

**Status:** resolved

- [ ] `IRevocationChecker` en Infrastructure prueba primero OCSP y, si falla, CRL, con BouncyCastle. Recibe si la comprobación está permitida (el ajuste "Comprobar certificados en línea"). Si no lo está, o no hay red, devuelve "no comprobado".
- [ ] VerificarDocumento consulta la revocación siempre a fecha de hoy. Un certificado revocado da No válida aunque la hora declarada sea anterior.
- [ ] `ITimestampClient` en Infrastructure, cliente RFC 3161, sin dirección por defecto. FirmarDocumento lo usa solo si el sello está activado y hay dirección, a través del callback de sello de tiempo del motor, y reserva espacio suficiente en `/Contents`.
- [ ] Si la TSA falla, FirmarDocumento firma en B-B y el resultado lo indica ("firmado sin sello de tiempo"). Con la dirección vacía o el sello apagado no se intenta la conexión.
- [ ] Pruebas:
  - S1, con `IRevocationChecker` simulado: no revocado → Válida; revocado → No válida, también con hora declarada antigua; sin red o con el ajuste apagado → No comprobada.
  - S1, con una TSA local (BouncyCastle `TimeStampResponseGenerator`): B-T correcto y verificado con su hora garantizada; la TSA que falla da B-B con la indicación; sin dirección no hay conexión.
  - La implementación de OCSP/CRL se prueba con respuestas generadas en local con BouncyCastle.
  - S2: la parte de sello de tiempo de la batería de contrato.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 7544de1 Fusiona ticket 04: revocación y sello de tiempo. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
