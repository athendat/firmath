# 14: Recordar dónde coloco la firma

**What to build:** Con "Recordar dónde coloco la firma" activado, al abrir un PDF parecido al último firmado, la apariencia aparece ya colocada donde la puso la última vez. Parecido significa el mismo número de páginas y el mismo tamaño en esa página. Spec: historias 45 y 86.

**Blocked by:** 09, 13

**Status:** resolved

- [ ] Al firmar se guarda la última colocación: página, rectángulo, número de páginas del documento y tamaño de esa página. Se guarda una sola.
- [ ] ColocarFirma la propone solo si coinciden el número de páginas y el tamaño de la página. Si no, no propone nada.
- [ ] Con el ajuste apagado no se propone ni se guarda.
- [ ] La pista de Colocar indica que la firma ya está colocada y que se puede mover.
- [ ] Pruebas:
  - S1: los casos con mismo documento, distinto número de páginas, distinto tamaño de página y ajuste apagado.
  - S3: Colocar llega con la apariencia colocada y Continuar activo.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 8d6b7a1 Fusiona ticket 14: recordar dónde coloco la firma. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
