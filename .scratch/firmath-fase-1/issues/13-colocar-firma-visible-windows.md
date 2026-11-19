# 13: Colocar una firma visible en Windows

**What to build:** Después de abrir un PDF, el usuario llega a Colocar ("Paso 2 de 3"), ve las páginas con miniaturas, hace clic donde quiere la apariencia, la mueve y la redimensiona con el ratón o las flechas, y firma con la apariencia visible. Si el PDF ya tiene firmas, Colocar lo avisa. Si tiene una certificación que no admite más firmas, no le deja continuar. Spec: historias 34 a 44, 46 y 47.

**Blocked by:** 08, 12

**Status:** resolved

- [ ] `IPdfPageRenderer` en Windows.Common, con Windows.Data.Pdf. Las páginas se ven con su color real.
- [ ] ColocarViewModel sobre ColocarFirma (ticket 02). FirmarDocumento recibe la colocación y el PNG de `IAppearanceRenderer`.
- [ ] Pantalla Colocar en WinUI con los textos del diseño:
  - barra de pasos, miniaturas, pista, recuadro con esquinas y flechas del teclado;
  - "No se puede colocar encima de una firma existente.";
  - aviso "Este PDF ya tiene 1 firma válida de {nombre}. Ver firmas", con el estado de VerificarDocumento;
  - "Firmar sin que se vea la firma en la página";
  - "Cambiar apariencia", "Continuar", "Atrás" y "Cancelar".
- [ ] Con DocMDP P=1 se muestra en lacre "No admite más firmas": "Quien firmó este documento no permite añadir firmas.", con la salida "Ver firmas", y Continuar queda desactivado.
- [ ] Continuar solo se activa con la apariencia colocada o la firma invisible elegida. Confirmar muestra la página y "Cambiar".
- [ ] Prueba S3: Continuar activo o no, el aviso de firmas existentes, el bloqueo por DocMDP y la firma visible de principio a fin.
- [ ] Comprobación manual: firmar con apariencia visible y abrir el firmado.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: dd7486a Fusiona ticket 13: colocar una firma visible en Windows. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
