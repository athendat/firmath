# 05: Motor iText y batería de contrato completa sobre los dos motores

**What to build:** Un desarrollador puede cambiar miPDFlib por iText con una sola línea de registro, y la misma batería de contrato demuestra que los dos motores cumplen `IPdfEngine`. Spec: historias 98 y 99; ADR 0001 y ADR 0003.

**Blocked by:** 04

**Status:** resolved

- [ ] `ITextEngine`, con iText 9.8 y su adaptador de BouncyCastle, portado de la demo de ComiteCelimar (`FirmaPdfIText`, `VerificacionPdfIText`, `EstructuraPdf`). Sin reglas de FIRMATH dentro: solo hechos y operaciones de bajo nivel.
- [ ] La batería de contrato es abstracta y se ejecuta contra `MiPdfEngine` y contra `ITextEngine`. Cubre las 35 pruebas del prototipo de evaluación:
  - firma incremental y segunda firma;
  - manipulación;
  - firma visible con CropBox y rotación, y firma invisible;
  - campos existentes;
  - tipos de cambio por revisión;
  - DocMDP;
  - PDF cifrado;
  - sello de tiempo;
  - PKCS#7.
- [ ] Las diferencias entre motores se resuelven en el adaptador, no en Core, para que la batería pase igual con los dos.
- [ ] Las pruebas S1 de los tickets 02 a 04 también pasan si se registra `ITextEngine` en lugar de `MiPdfEngine`, con una ejecución parametrizada o una categoría aparte.
- [ ] Ninguna app referencia `Firmath.Pdf.IText`. El motor se elige al compilar con `AddFirmathPdf<TMotor>()`.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 83ebcf0 Fusiona ticket 05: motor iText y contrato completo. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
