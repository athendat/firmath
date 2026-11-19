# 11: Mis certificados en Windows

**What to build:** El usuario puede recordar su certificado en el equipo, verlo en Mis certificados desde la etiqueta de la cabecera, elegir uno como predeterminado y quitarlo. Cuando faltan 30 días o menos para el vencimiento, la etiqueta se vuelve ámbar y la Mesa muestra un aviso. Spec: historias 9, 21 a 24, 49, 54 y 78 a 82.

**Blocked by:** 07

**Status:** resolved

- [ ] `ICertificateStore` en Windows.Common guarda el `.p12` tal cual, cifrado además con DPAPI de CurrentUser. La contraseña nunca se guarda.
- [ ] GestionarCertificados en Core: lista los certificados (Vigente, Vence pronto con 30 días o menos, o Vencido), marca uno como predeterminado y los quita.
- [ ] En Importar, la casilla "Recordar este certificado en este equipo" viene marcada.
- [ ] Cabecera de la Mesa: etiqueta con el certificado predeterminado; en ámbar si vence pronto; lleva a Mis certificados.
- [ ] Aviso de la Mesa: "Tu certificado vence el {fecha}." con un solo certificado, y "Tu certificado de {titular} vence el {fecha}." con varios. En todos los textos se escribe "Renuévalo".
- [ ] En Confirmar, la tarjeta del certificado permite "Elegir otro". Un certificado vencido o revocado muestra su error con la salida "Elegir otro certificado".
- [ ] Pantalla Mis certificados con los textos del diseño de Windows ("Guardados cifrados con tu cuenta de Windows…", "Añadir certificado", "Usar por defecto", "Quitar").
- [ ] Pruebas:
  - S1: el límite de 30 días con un `IClock` simulado; predeterminado y quitar, con un almacén en memoria.
  - S3: la etiqueta, el aviso con uno y con varios certificados, y sus textos.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 7436591 Fusiona ticket 11: mis certificados en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
