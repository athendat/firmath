# 01: Preparar la solución

**What to build:** Dejar la solución lista para que los siguientes tickets solo tengan que añadir comportamiento. Al terminar, todo compila y `dotnet test` pasa en verde. Spec: `../spec.md`.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] Core, Infrastructure, Presentation y los proyectos de motor compilan para `net10.0;net11.0`. Windows.Common, para `net10.0-windows10.0.19041.0;net11.0-windows10.0.19041.0`, con versión mínima de sistema 10.0.14393.0.
- [ ] WinUI en `net10.0-windows10.0.19041.0`, con mínimo 10.0.17763 y empaquetado MSIX. MAUI solo para `net11.0-android`. WPF queda como esqueleto en `net10.0-windows`.
- [ ] Hay `Directory.Build.props` (nullable, usings implícitos, análisis) y `Directory.Packages.props` con gestión central de paquetes. Las versiones se quitan de los csproj.
- [ ] Hay proyectos nuevos `Firmath.Pdf.MiPdf` (miPDFlib 1.5.0), `Firmath.Pdf.IText` (vacío por ahora) y `tests/Firmath.Pdf.Contract.Tests`, añadidos a `Firmath.slnx`.
- [ ] Las referencias siguen la arquitectura: Core no depende de nadie; Infrastructure y los motores dependen de Core; Presentation depende de Core; las apps dependen de todos. Ningún tipo de miPDFlib ni de iText sale de su proyecto (ADR 0003).
- [ ] Hay un método de extensión compartido que registra Core, Infrastructure, el motor (`AddFirmathPdf<TMotor>()`) y los ViewModels. WinUI y MAUI arrancan con Microsoft.Extensions.Hosting y DI.
- [ ] Se eliminan las plantillas (`Class1`, `UnitTest1`, `MainPageViewModel` de ejemplo, el icono y el color por defecto de MAUI). Cada proyecto de pruebas tiene al menos una prueba real trivial.
- [ ] `dotnet build` de la solución y `dotnet test` pasan en verde, con el SDK 11.0.100.

## Comments

- 2026-11-19: Fusionado en firmath-fase-1: 8ffb79d Fusiona ticket 01: preparar la solución. Revisado contra la spec, el ticket y las ADR; compilación sin avisos y pruebas en verde.
