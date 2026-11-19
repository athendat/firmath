# 08: Verificar en Windows

**What to build:** El usuario abre un PDF en Verificar desde el enlace de la Mesa y ve cada firma con uno de los cuatro estados, su frase llana y los Detalles técnicos. Spec: historias 30, 67 a 75 y 77.

**Blocked by:** 03, 07

**Status:** resolved

- [ ] VerificarViewModel sobre VerificarDocumento (ticket 03). Lleva los textos del diseño de Windows: palabras de estado, frases, metadatos y el resumen ("3 firmas: 1 válida, 1 no comprobada, 1 con cambios").
- [ ] Pantalla Verificar en WinUI:
  - tarjetas de firma con icono más palabra en sello-valido, ambar o lacre;
  - "Firma {n} de {total} · página {p}";
  - "Detalles técnicos" y "Ocultar detalles técnicos";
  - "Este PDF no tiene firmas digitales" con "Firmar este documento";
  - "Abrir otro PDF" y "Volver a Firmar".
- [ ] El enlace "¿Recibiste un PDF firmado? Verifícalo" en la Mesa.
- [ ] Prueba S3: cada estado con sus textos, el resumen y un PDF sin firmas.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: cb5f323 Fusiona ticket 08: verificar en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
