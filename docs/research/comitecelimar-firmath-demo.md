# Investigación: módulo FIRMATH de demostración en ComiteCelimar

**Fecha:** 18-nov-2026
**Proyecto analizado (solo lectura):** `C:\Users\lazaro\Documents\Trabajo Chacha\ComiteCelimar` (en adelante `CC\`). No es un repositorio git.
**Destino:** la nueva solución limpia `C:\Users\lazaro\WORKSPACE\projects\FIRMATH` (`Firmath.slnx`, con `src/Firmath.App.Wpf`, `Firmath.App.WinUI` y `Firmath.App.Maui`).

Notación de las citas: `ruta:línea` dentro de `CC\`; `investigacion:N` abrevia `CC\docs\investigacion-firmath-pdf.md:N`, que es el único archivo de `CC\docs` y la fuente de la investigación web ya hecha (licencias, PAdES, AC cubanas). Por instrucción del usuario, este informe no consulta Internet. **[disco]** significa comprobado además en el `LICENSE`/`.nuspec` de la caché NuGet local (`%USERPROFILE%\.nuget\packages`). **[doc CC]** significa que solo lo afirma esa investigación y no se pudo contrastar con nada local.

---

## 1. Dónde está FIRMATH en ComiteCelimar

| Archivo | Qué contiene | Cita |
|---|---|---|
| `docs/investigacion-firmath-pdf.md` | Investigación de bibliotecas (≈640 líneas): pruebas con PDFsharp, iTextSharp.LGPLv2.Core, miPDFlib, iText 9.8, Windows.Data.Pdf y Docnet; fragmentos de código, riesgos y decisiones | todo el archivo |
| `README.md` §«FIRMATH · firma digital de PDF» | Arquitectura, comportamiento clave, pruebas automáticas, pruebas manuales hechas y pendientes | `README.md:83-158` |
| `LEEME.md` §«FIRMATH · firmar PDF» | Manual de usuario: flujo Abrir › Colocar › Firmar, Verificar y almacenamiento | `LEEME.md:36-52` |
| **`Firmath.Core/`** (biblioteca portable `net10.0`) | | `Firmath.Core/Firmath.Core.csproj:1-18` |
| ├ `FirmaPdf.cs` | `SolicitudFirma`, `IFirmaPdf`, `FirmaPdfIText` y `FirmaExterna` (`IExternalSignature`) | `FirmaPdf.cs:14-205` |
| ├ `VerificacionPdf.cs` | `IVerificacionPdf`, `EstadoFirma`, `FirmaVerificada` y `VerificacionPdfIText` (cadena con `X509Chain`) | `VerificacionPdf.cs:11-291` |
| ├ `EstructuraPdf.cs` | `CampoFirma`, `EstructuraPdf` (páginas y firmas existentes) y `PdfComun` (abrir, traducir errores, ubicación de widgets) | `EstructuraPdf.cs:12-128` |
| ├ `Certificados.cs` | `DatosCertificado`, `CertificadoAbierto`, `IAlmacenSeguro`, `Pkcs12` (carga) y `Nombres` (X.500) | `Certificados.cs:7-134` |
| ├ `Geometria.cs` | `RectPdf`, `TamanoPdf` y `GeometriaPagina` (CropBox y `/Rotate`) | `Geometria.cs:4-63` |
| └ `Errores.cs` | `FallaFirmath` y `FirmathExcepcion` | `Errores.cs:4-24` |
| **`Firmath.Core.Tests/`** (xUnit) | 29 pruebas y un verificador independiente | `PruebasFirmath.cs`, `Ayudas.cs` |
| **Raíz (WPF, `ComiteCelimar.csproj`)** | | |
| ├ `FirmathServicios.cs` | Contratos de plataforma: `ICertificadosFirmath`, `IVisorPdf`, `IDocumentoPdf` y `FirmaExistente` | `FirmathServicios.cs:11-49` |
| ├ `FirmathPdfWindows.cs` | `VisorPdfWindows` y `DocumentoPdfWindows` (Windows.Data.Pdf, caché LRU de 48) | `FirmathPdfWindows.cs:16-115` |
| ├ `FirmathCertificados.cs` | `CertificadosFirmath` y `AlmacenSeguroDpapi` | `FirmathCertificados.cs:13-75` |
| ├ `FirmathAlmacen.cs` | `firmath.json`, carpeta de certificados DPAPI y carpeta de autoridades | `FirmathAlmacen.cs:8-51` |
| ├ `FirmathModelos.cs` | `DatosFirmath`, `AjustesFirmath`, `FirmaVisible`, `PosicionFirma`, `RecienteFirmath`, `CertificadoRecordado`, `Vigencia` y `CertificadoElegible` | `FirmathModelos.cs:7-108` |
| ├ `FirmathGestion.cs` | Reglas: vigencia (aviso a 30 días), nombres de salida, recientes, certificado predeterminado y estado del lanzador | `FirmathGestion.cs:7-144` |
| ├ `FirmathApariencia.cs` | Composición de la firma visible (trazo, texto o imagen, más líneas y logo) → PNG | `FirmathApariencia.cs:14-169` |
| ├ `FirmathAviso.cs` | Aviso dentro de la pantalla (sin ventanas emergentes) | `FirmathAviso.cs:14-72` |
| └ `Firmath.xaml` / `Firmath.xaml.cs` | Interfaz completa (≈63 KB + 68 KB) | p. ej. `Firmath.xaml.cs:592-672` (Firmar), `739-770` (Verificar) |
| `Publicacion/` | Binarios publicados: `Firmath.Core.dll`, `itext.*.dll` 9.8.0, `BouncyCastle.Cryptography.dll` y `ComiteCelimar.deps.json` | `Publicacion/ComiteCelimar.deps.json` |

**Lo que no hay:** certificados de muestra (`.p12`, `.pfx`, `.cer`), PDF de muestra, ADR, notas `.scratch` ni `AGENTS.md`/`CLAUDE.md`. Las pruebas generan en tiempo de ejecución certificados autofirmados RSA 2048 y ECDSA P-384 con contraseñas fijas de prueba, y los PDF con iText (`Firmath.Core.Tests/Ayudas.cs:24-62`). Los PDF reales firmados (actas de ATHENDAT) no están en el proyecto: se probaron desde fuera, con la variable `FIRMATH_PDFS_REALES` (`PruebasFirmath.cs:350-368`, `README.md:145`).

---

## 2. Tecnología y bibliotecas

**Pila:** C# / .NET 10. El núcleo es `net10.0` (`Firmath.Core.csproj:5`) y la app es WPF `net10.0-windows10.0.19041.0` con WPF-UI 4.3.0 (`ComiteCelimar.csproj:3,6`). No hay `.sln` (`README.md:93`).

| Paquete | Versión | Uso | Licencia | ¿Sirve para una app comercial de código cerrado? |
|---|---|---|---|---|
| `itext` (iText Core) | 9.8.0 (`Firmath.Core.csproj:12`) | **Biblioteca PDF:** lectura, `PdfPadesSigner`, `SignatureUtil`/`PdfPKCS7`, AcroForm y apariencias | **AGPL-3.0 o comercial (doble licencia)**. `investigacion:42,97` (AGPL; versión 9.8.0 del 30-sep-2026 según `investigacion:621`). [disco] `itext/9.8.0/LICENSE.md`: «offered under a commercial and under the AGPL license» | **No con la AGPL.** Solo con una licencia comercial de Apryse (de pago) |
| `itext.bouncy-castle-adapter` | 9.8.0 (`Firmath.Core.csproj:13`) | Adaptador de iText a BouncyCastle (`X509CertificateBC`, `TSAClientBouncyCastle`) | AGPL o comercial [disco] `.nuspec` `licenseUrl` agpl | No (igual que iText) |
| `itext.commons` | 9.8.0 (transitivo) | | AGPL o comercial [disco] | No |
| `BouncyCastle.Cryptography` | 2.7.0 (transitivo del adaptador; `deps.json`) | ASN.1, X.509 y TSP por debajo de iText | **MIT**: `investigacion:86,99`; [disco] `bouncycastle.cryptography/2.7.0/LICENSE.md` y `.nuspec` (`license type="expression"` MIT) | **Sí** |
| .NET 10 BCL (`X509CertificateLoader`, `X509Chain`, `ProtectedData`, `System.Security.Cryptography.Pkcs`) | framework | p12, cadena, DPAPI y CMS en las pruebas | MIT | Sí |
| `System.Security.Cryptography.Pkcs` | 10.0.15 (solo en las pruebas, `Firmath.Core.Tests.csproj:14`) | Verificador independiente con `SignedCms` | MIT | Sí |
| Windows.Data.Pdf (WinRT) | Windows 10 2004+ | Dibujado de páginas | Componente de Windows | Sí (solo Windows) |
| `WPF-UI` | 4.3.0 | Interfaz | MIT [disco] | Sí |
| xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1 | pruebas | | Apache-2.0 / MIT (sin verificar aquí) | Sí |

**Conclusión de licencias:** la demo funciona **solo porque es de uso personal**. La investigación lo dice expresamente: «La app es de uso personal… No se tienen en cuenta el uso comercial» (`docs/investigacion-firmath-pdf.md:6-8`), y el README avisa: «iText 9.8.0 es AGPL… si se entrega la app a terceros, su código debería ofrecerse bajo AGPL» (`README.md:127`). **Para FIRMATH como producto comercial cerrado, iText no se puede usar sin comprar una licencia.**

Alternativas evaluadas en la investigación [doc CC]:
- **miPDFlib 1.4.0** (Apache-2.0, muy nueva, un solo autor, «construida con IA») (`investigacion:32,197-212`).
- **iTextSharp.LGPLv2.Core 3.8.7** (LGPL, código de 2009, arrastra SkiaSharp) (`investigacion:34`).
- **PDFsharp 6.2.4** (MIT): rechazada porque **no es incremental** (la 2.ª firma rompe la 1.ª) y no es PAdES. Desde la 6.5 es AGPL (`investigacion:33,538-541`).
- **Implementación propia**: estimada en 8-14 semanas (`investigacion:155-195`).

---

## 3. Flujo de firma tal como está implementado

Punto de entrada en la interfaz: `Firmath.xaml.cs:592-672`. En el núcleo: `FirmaPdfIText.Firmar` (`FirmaPdf.cs:55-122`).

1. **Comprobaciones previas en la interfaz** (`Firmath.xaml.cs:596-627`):
   - hay un certificado elegido y vigente;
   - se escribió la contraseña;
   - el nombre se normaliza (`FirmathGestion.NormalizarNombre`, `FirmathGestion.cs:82-87`);
   - el destino no es el original;
   - si el destino existe, se propone «nombre (2).pdf» (`FirmathGestion.cs:74-80`) y se pide repetir;
   - se comprueba que se puede escribir en la carpeta.
2. **Carga del PKCS#12** en el momento de firmar, desde la copia DPAPI o desde la ruta de la sesión (`Firmath.xaml.cs:614`). `Pkcs12.Cargar` usa `X509CertificateLoader.LoadPkcs12Collection(bytes, contraseña, EphemeralKeySet en Windows / DefaultKeySet en otros)` (`Certificados.cs:48,54`):
   - elige el primer certificado con clave privada y exige que la clave sea RSA o ECDSA (`Certificados.cs:62-72`);
   - el resto de la colección se usa como **intermedios** (`Certificados.cs:73-74`);
   - los bytes del PFX se borran con `CryptographicOperations.ZeroMemory` (`Certificados.cs:84`; `FirmathCertificados.cs:23`).
3. **Apariencia:** si la firma es visible, WPF compone un PNG de 300×112 unidades a escala 4 (1200×448 px), con **fondo transparente** (`FirmathApariencia.cs:19,155-168`):
   - columna izquierda: el trazo (tinta ISF), el nombre en letra manuscrita (Segoe Script, Ink Free o Lucida Handwriting) o una imagen (`FirmathApariencia.cs:22-27,121-137`);
   - columna derecha: logo opcional y líneas «Firmado digitalmente», «por {titular}», «dd/MM/yyyy HH:mm», «Motivo: …» y lugar (por defecto «La Habana»), cada una según su opción (`FirmathApariencia.cs:104-112`; `FirmathModelos.cs:31-48`).
4. **`SolicitudFirma`** (`FirmaPdf.cs:14-35`): `Origen`, `Destino`, `ContrasenaPdf`, `Certificado`, `Intermedios`, `Pagina`, `Area` (`RectPdf`, puntos, origen arriba a la izquierda), `AparienciaPng`, `Motivo`, `Lugar`, `Fecha` y `UrlSelloTiempo`. La interfaz la rellena en `Firmath.xaml.cs:631-638` y **nunca pone `UrlSelloTiempo`**.
5. **Validaciones del núcleo** (`FirmaPdf.cs:57-73`):
   - el certificado tiene clave privada y está vigente en la fecha (`CertificadoVencido`);
   - el origen no es el destino;
   - lee `EstructuraPdf` (páginas y firmas existentes);
   - si la firma es visible: la página existe, el área no está vacía y **no se superpone** a otra firma visible (`AreaOcupada`, `Geometria.cs:11`).
6. **Colocación y coordenadas:** en la interfaz, el tamaño por defecto es 180×67 pt y el mínimo 60×24 (`Firmath.xaml.cs:27`). La firma se coloca con un clic centrado en el punto (`Firmath.xaml.cs:424-437`), se mueve arrastrando o con las flechas (2 pt, o 10 con Mayús; `Firmath.xaml.cs:460-473`), se redimensiona desde las esquinas (`475-492`) y se limita a la página (`415-417`). La última posición se recuerda contando la página **desde el final** (`FirmathModelos.cs:51-58`; `Firmath.xaml.cs:298-302,666-667`). En el núcleo, `GeometriaPagina.AUsuario` convierte del contrato (origen arriba, página vista ya rotada) al espacio de usuario del PDF teniendo en cuenta el **CropBox** y **`/Rotate` 0/90/180/270** (`Geometria.cs:21-63`). La geometría sale de `GetCropBox()` y `GetRotation()` (`EstructuraPdf.cs:84-88`).
7. **Archivo temporal:** `.{nombre}.{guid}.tmp` en la carpeta de destino, con `FileMode.CreateNew` (`FirmaPdf.cs:75-86`).
8. **Propiedades del firmante** (`FirmaPdf.cs:124-145`):
   - nombre de campo `FIRMATH_yyyyMMdd_HHmmss`, con sufijo `_2`, `_3`… si ya existe;
   - `SetClaimedSignDate(Fecha)` (será el `/M`), `SetReason` y `SetLocation`;
   - visible: `SetPageNumber` + `SetPageRect`, y `SignatureFieldAppearance.SetContent(ImageData PNG)`; sin PNG, el texto «Firmado digitalmente por {CN}\n{fecha}»;
   - invisible: solo `SetPageNumber(1)`, sin rectángulo.
9. **Firma PAdES:** `new PdfPadesSigner(lector, salida)` y después `SignWithBaselineBProfile`, o `SignWithBaselineTProfile` con `TSAClientBouncyCastle(url)` si hay TSA (`FirmaPdf.cs:96-98`). `PdfPadesSigner` trabaja en **modo append** (actualización incremental) por defecto. iText se encarga del marcador `/Contents`, del `/ByteRange`, del tamaño reservado y del CMS. No hay código propio de ByteRange en la firma (`investigacion:592`).
   - **Firma criptográfica:** `FirmaExterna` firma con la clave de .NET: RSA PKCS#1 v1.5 o ECDSA (DER, Rfc3279), **siempre con SHA-256**, también con claves P-384 (`FirmaPdf.cs:186-205`).
   - **Cadena incluida en el CMS:** el firmante y los intermedios del p12, sin duplicados (`FirmaPdf.cs:156-163`). BouncyCastle aparece solo como envoltorio `X509CertificateBC`.
   - **CMS resultante** (comprobado en las pruebas): `/SubFilter ETSI.CAdES.detached`; atributos firmados content-type, message-digest y **signing-certificate-v2** (`1.2.840.113549.1.9.16.2.47`), **sin signing-time** (`1.2.840.113549.1.9.5`), como pide ETSI EN 319 142-1 (`PruebasFirmath.cs:128-130`; `investigacion:327-333`).
10. **Sello de tiempo:** solo en el núcleo. Un fallo de red se convierte en `SinSelloTiempo` (`FirmaPdf.cs:105-108,147-154`). Se probó con freetsa.org: el resultado fue «PAdES B-T» y, con una TSA que no responde, `SinSelloTiempo` sin dejar archivos (`README.md:148`).
11. **Comprobación antes de entregar** (`FirmaPdf.cs:166-182`): reabre el temporal y exige `firmas antes + 1` firmas. Una firma `FIRMATH_` que cubre todo el documento debe pasar `VerifySignatureIntegrityAndAuthenticity`. Las firmas anteriores que ya estaban rotas no bloquean.
12. **Guardado:** `File.Move(temporal, destino, overwrite: false)`. Si falla, la falla es `SinPermisoGuardar` («Ya existe un archivo con ese nombre» o «No podemos guardar en esa carpeta»). El temporal se borra siempre en un `finally` (`FirmaPdf.cs:113-121`).
13. **Nombre de salida:** `{nombre original}{sufijo}.pdf`, con sufijo por defecto `_firmado`, en la carpeta por defecto `Documentos\Firmados` (`FirmathGestion.cs:54-71`; `FirmathAlmacen.cs:39`).
14. **El original no se toca:** las pruebas comprueban que el firmado empieza con los bytes exactos del original (`PruebasFirmath.cs:46-48,115-116`).
15. **PDF cifrado:** se puede abrir con la contraseña de usuario, pero iText exige la de **propietario** para firmar. `BadPasswordException` se convierte en `PdfProtegido` (`FirmaPdf.cs:100-104`; `PruebasFirmath.cs:304-315`).
16. **Después de firmar:** se guarda la última posición, se añade el documento a los recientes (máximo 8) y se muestra la vista «Firmado» (`Firmath.xaml.cs:666-671`; `FirmathGestion.cs:98-103`).

**Nivel PAdES alcanzado:** **B-B** por defecto. **B-T** solo desde el núcleo, con una URL de TSA (sin interfaz). **B-LT y B-LTA no están implementados** (`README.md:152`).

---

## 4. Flujo de verificación

`VerificacionPdfIText.Verificar` (`VerificacionPdf.cs:61-291`). La interfaz la crea con `new VerificacionPdfIText(FirmathAlmacen.Autoridades())` (`Firmath.xaml.cs:744`).

1. Lee todos los bytes del archivo y lo abre con iText, usando la contraseña de apertura si la hay (`VerificacionPdf.cs:68-73`).
2. Obtiene `SignatureUtil.GetSignatureNames()` y los ordena por revisión. Si no hay firmas, devuelve una lista vacía (`VerificacionPdf.cs:76-78`).
3. **Cambios posteriores:** si el `/ByteRange` de la última firma no termina en el final del archivo, hubo cambios después de esa firma. Esto **no se tiene en cuenta si el catálogo tiene `/DSS`**, para permitir LTV (`VerificacionPdf.cs:80-83,89-97`).
4. Para cada firma (`Una`, `VerificacionPdf.cs:99-186`):
   - **página** del primer widget (busca en `/Annots` si falta `/P`; 0 si la firma es invisible) (`EstructuraPdf.cs:91-111`);
   - `ReadSignatureData`. Si falla: «Firma ilegible», estado Inválida (`VerificacionPdf.cs:104-116`);
   - **integridad:** `p7.VerifySignatureIntegrityAndAuthenticity()`;
   - certificado firmante y certificados extra del CMS, pasados a `X509Certificate2`;
   - **hora:** la del sello de tiempo si existe; si no, `GetSignDate()`, es decir, la **hora declarada** por el firmante (`VerificacionPdf.cs:128-129`);
   - **nivel** según el `/SubFilter` (`VerificacionPdf.cs:199-207`): `ETSI.CAdES.detached` = B-B, B-T si hay sello, B-LT si hay `/DSS` y sello; `ETSI.RFC3161` = sello de documento (B-LTA); `adbe.pkcs7.detached` = «PKCS#7 (no PAdES)»; y los formatos SHA-1 antiguos;
   - **cadena** (`VerificacionPdf.cs:238-290`): primero comprueba la vigencia del firmante en la hora de firma (si no, `Vencido`). Después construye la cadena con las **anclas propias** (`CustomRootTrust` y `CustomTrustStore` con los `.cer`, `.crt` y `.pem` de `%LOCALAPPDATA%\ComiteCelimar\firmath-autoridades`, `FirmathAlmacen.cs:15-28`). Si eso falla y `confiarEnSistema` (por defecto true), la vuelve a construir con el **almacén de Windows**. Política: `DisableCertificateDownloads = true` (sin AIA), `RevocationMode = NoCheck`, `VerificationTime = hora` e `IgnoreWrongUsage` (`VerificacionPdf.cs:275-278`). Los flags se convierten en Revocado/NotSignatureValid → `Invalida`, NotTimeValid → `Vencido`, y UntrustedRoot/PartialChain → `NoConfiable` (el texto nombra la raíz).
   - **hash del documento** mostrado: lo recalcula sobre el ByteRange con `IncrementalHash` y muestra «SHA-256 · abcd…wxyz» (`VerificacionPdf.cs:216-231`).
5. **Estados** (`EstadoFirma { Valida, NoComprobada, Invalida }`, `VerificacionPdf.cs:17`). Se evalúan por prioridad (`VerificacionPdf.cs:137-169`):

| Condición | Estado | `Palabra` |
|---|---|---|
| No íntegra | Invalida | «Documento modificado» |
| Certificado no vigente en la hora | Invalida | «Certificado vencido» |
| Cadena inválida (revocada en la caché o firma de la AC incorrecta) | Invalida | «Certificado no válido» |
| Cambios sin firmar tras la última firma | Invalida | «Cambios posteriores» |
| Cadena hasta un ancla (propia o de Windows) | Valida | «Válida» (o «Sello de tiempo válido») |
| Íntegra, pero raíz desconocida | NoComprobada | «No comprobada» |

   `FirmaVerificada` incluye textos ya redactados (`Palabra`, `Texto`, `Meta`) y datos técnicos: `Formato` («… · revisión i de n»), `Algoritmo` («RSA 2048 · SHA-256» o «ECDSA P-384»), `Hash`, `Emisor`, `NumeroSerie` (con «:»), `Hora` («sello de tiempo (hora garantizada)» o «declarada por el equipo del firmante»), `Integra`, `CadenaConfiable`, `CambiosPosteriores` y `FechaFirma` (`VerificacionPdf.cs:20-53,171-185`). Además, `Meta` añade «sin revisar revocación» cuando la cadena es confiable (`VerificacionPdf.cs:171`).
6. **Revocación (OCSP/CRL): no se comprueba.** El modo es `NoCheck` y no hay descargas (`VerificacionPdf.cs:59,275-276`; `LEEME.md:52`; `README.md:116,152`). El valor `FallaFirmath.CertificadoRevocado` existe (`Errores.cs:9`), pero el núcleo nunca lo lanza.
7. **AC cubanas:** su raíz se trata como **ancla propia**, sin tocar el almacén de Windows (`investigacion:36,515-532,554-559`). En la interfaz, «Comprobar de nuevo» abre la carpeta de autoridades para copiar allí el `.cer` (`Firmath.xaml.cs:785-801`). **Resultado real:** tres actas de ATHENDAT, con dos firmas cada una, ECDSA P-384/SHA-384, `adbe.pkcs7.detached`, emisor «Autoridad de Certificación de la Empresa XETID» y raíz «Autoridad de Certificación Servicio Central Cifrado» (instalada en Windows en ese equipo). Todas salieron íntegras y «Válidas»; sin esa raíz habrían salido «No comprobadas» (`README.md:145`).
8. **Verificador independiente** (solo en las pruebas): busca los `/ByteRange` con una expresión regular, extrae y decodifica `/Contents` con `AsnReader` (quitando el relleno de ceros) y ejecuta `SignedCms.CheckSignature(verifySignatureOnly: true)`. También devuelve los OID de los atributos firmados (`Ayudas.cs:95-127`).

---

## 5. Gestión de certificados

- **Importar:** solo acepta las extensiones `.p12` y `.pfx` (`Firmath.xaml.cs:891-905`). Pide la contraseña, abre el archivo con `Pkcs12.CargarArchivo` y muestra titular, emisor (O, o CN), validez y tipo (`Firmath.xaml.cs:910-955`).
- **Datos visibles:** `Pkcs12.Leer` devuelve `Titular` (CN), `Emisor` (O del emisor, o su CN), `ValidoDesde`/`ValidoHasta`, `Huella`, `NumeroSerie` y `Tipo`. El tipo se deduce con una heurística: «Persona natural» si hay givenName o surname; «Persona jurídica» si O = CN o el CN contiene una forma societaria (S.A., S.R.L., MIPYME, EMPRESA, MINISTERIO…); si no, «Sin determinar» (`Certificados.cs:88-114`).
- **Almacenamiento («Recordar este certificado en este equipo»):** se guarda **el PFX tal cual** (sigue cifrado con su contraseña), envuelto además con **DPAPI CurrentUser** y la entropía `"ComiteCelimar.FIRMATH.certificado.v1"`, en `%LOCALAPPDATA%\ComiteCelimar\firmath-certificados\{guid}.p12.dpapi`. La escritura es atómica: `.tmp` y luego renombrado (`FirmathCertificados.cs:28-41,47-74`; `FirmathAlmacen.cs:13`). Los metadatos (`CertificadoRecordado`) van en `firmath.json` (`FirmathModelos.cs:77-83`). Si no se marca «Recordar», el certificado queda **solo para la sesión** (se guarda la ruta en memoria) (`Firmath.xaml.cs:978-983`). Los duplicados se evitan por huella (`Firmath.xaml.cs:963`).
- **Contraseña:** **nunca se guarda**. Se pide en cada firma y el campo se vacía en un `finally` (`FirmathCertificados.cs:11`; `Firmath.xaml.cs:598,662,929`). Una contraseña incorrecta se reconoce por HResult `0x80070056` o por el texto del mensaje (`Certificados.cs:57-60`).
- **Clave privada en memoria:** `EphemeralKeySet` en Windows, para que no se escriba en el perfil del usuario (`Certificados.cs:46-48`).
- **Vigencia y avisos:** `Vigente`, `VencePronto` (≤ **30 días**, `FirmathGestion.cs:11`), `Vencido` y `AunNoVigente`, con frases propias (`FirmathGestion.cs:16-50`). Un certificado vencido o aún no vigente no puede continuar al importarse (`Firmath.xaml.cs:940,947-952`) ni firmar (`Firmath.xaml.cs:597,626`; `FirmaPdf.cs:59-60`).
- **Certificado predeterminado:** el marcado y vigente; si no hay, el vigente que vence más tarde (`FirmathGestion.cs:110-113`).
- **Olvidar:** borra el blob DPAPI (`FirmathCertificados.cs:43,70-74`).

---

## 6. Vocabulario del dominio (para el glosario)

| Término (es) | Significado en el código | Cita |
|---|---|---|
| Firmar / Verificar | Las dos operaciones del núcleo (`IFirmaPdf`, `IVerificacionPdf`) | `FirmaPdf.cs:38`, `VerificacionPdf.cs:11` |
| Solicitud de firma | Datos de entrada para firmar | `FirmaPdf.cs:14` |
| Origen / Destino | PDF original (no se toca) / copia firmada | `FirmaPdf.cs:16-17` |
| Firma visible / sin firma visible (invisible) | Con o sin rectángulo de apariencia | `FirmaPdf.cs:26-27`, `LEEME.md:45` |
| Apariencia | Imagen PNG de la firma visible | `FirmaPdf.cs:28` |
| Área / Rectángulo / Página | Posición en puntos con origen arriba a la izquierda, sobre la página tal como se ve | `Geometria.cs:3-4` |
| Área ocupada / Choque | Superposición con una firma existente | `Errores.cs:15`, `Firmath.xaml.cs:420` |
| Campo de firma | Campo AcroForm `/Sig` (`FIRMATH_…`) | `EstructuraPdf.cs:12`, `FirmaPdf.cs:53` |
| Firma existente | Firma visible que ya está en el PDF | `FirmathServicios.cs:49` |
| Estructura del PDF / Geometría de página | Páginas, CropBox, rotación y firmas | `EstructuraPdf.cs:15`, `Geometria.cs:21` |
| Motivo / Lugar | `/Reason` y `/Location` | `FirmaPdf.cs:30-31` |
| Sello de tiempo / TSA | RFC 3161, nivel B-T | `FirmaPdf.cs:33-34` |
| Hora declarada / hora garantizada | `/M` del firmante / hora del sello de tiempo | `VerificacionPdf.cs:182` |
| Válida / No comprobada / Inválida | `EstadoFirma` | `VerificacionPdf.cs:17` |
| Documento modificado / Cambios posteriores / Firma ilegible / Certificado vencido / Certificado no válido | Motivos de invalidez | `VerificacionPdf.cs:110,140-156` |
| Integridad, cadena confiable, revisión i de n | Datos técnicos de la verificación | `VerificacionPdf.cs:40-42,177` |
| Autoridad de certificación (AC) / Autoridades de confianza / Ancla | Raíces propias en `firmath-autoridades` | `FirmathAlmacen.cs:14-15` |
| Certificado (.p12/.pfx), titular, emisor, huella, número de serie | `DatosCertificado` | `Certificados.cs:7-16` |
| Persona natural / Persona jurídica / Sin determinar | Tipo de titular | `Certificados.cs:103-114` |
| Certificado abierto | Certificado con clave privada e intermedios en memoria | `Certificados.cs:19` |
| Certificado recordado / de sesión / predeterminado / elegible | Certificado guardado con DPAPI / solo en memoria / el que se usa por defecto / el que se puede elegir | `FirmathModelos.cs:77-108` |
| Almacén seguro | `IAlmacenSeguro` (DPAPI, SecureStorage) | `Certificados.cs:35` |
| Vigencia: Vigente / Vence pronto / Vencido / Aún no vigente | `Vigencia` | `FirmathModelos.cs:85` |
| Falla (FallaFirmath): ContrasenaIncorrecta, CertificadoIlegible, CertificadoVencido, CertificadoRevocado, PdfProtegido, PdfDanado, SinPermisoGuardar, NoComprobada, AreaOcupada, SinSelloTiempo | Errores esperados | `Errores.cs:4-18` |
| Contraseña de apertura (usuario) / de propietario | Contraseñas de un PDF cifrado | `README.md:117`, `LEEME.md:50` |
| Modo de firma: Dibujo / Texto / Imagen; trazo | Origen de la apariencia | `FirmathModelos.cs:28` |
| Mesa, Abrir › Colocar › Firmar, Firmado, Primer uso, Recientes («Firmados hace poco»), Sufijo (`_firmado`) | Vocabulario de la interfaz | `LEEME.md:42-48`, `FirmathModelos.cs:20-26` |
| Aviso (Error, Atención, Info, Éxito) | Mensaje dentro de la pantalla | `FirmathAviso.cs:8` |
| AC cubanas: Softel, Segurmática, XETID, DATYS, Tecnomática; «Servicio Central Cifrado» (raíz observada) | Emisores esperados | `investigacion:9`, `README.md:145` |

---

## 7. Problemas, limitaciones, pendientes y decisiones registradas

**Decisiones (con motivo):**
- **iText 9.8.0 para firmar y verificar.** Era «la opción más completa y madura», y en las pruebas resultó incremental y conservó las firmas de otras herramientas (`investigacion:31,40-46`). La decisión se tomó **bajo el criterio de uso personal** (`investigacion:6-8`).
- **PDFsharp rechazado:** no es incremental (rompe la 1.ª firma) y usa `adbe.pkcs7.detached` sin atributos firmados (`investigacion:33,538-541`).
- **No escribir una biblioteca propia** (8-14 semanas), pero **sí el verificador independiente** para las pruebas (`investigacion:35,195`).
- **Anclas cubanas propias** con `CustomRootTrust`, sin tocar el almacén de Windows. Una `UntrustedRoot` se muestra como «No comprobada», no como «Inválida» (`investigacion:36,532`).
- **Guardar el PFX con DPAPI** (sin contraseña), en lugar de `X509Store`, para que la contraseña se compruebe en cada firma (`investigacion:509-513`).
- **Windows.Data.Pdf** para dibujar las páginas; por eso el TFM es `net10.0-windows10.0.19041.0` (`ComiteCelimar.csproj:2-3`; `investigacion:45`).
- **Núcleo portable sin WPF**, pensado para MAUI Android (`Firmath.Core.csproj:2-3`; `README.md:119-123`).
- **Fase 1 = B-B (+ B-T opcional)**; B-LT y B-LTA se dejan para después (`investigacion:567`).

**Pendientes y limitaciones declarados:**
- **No se ha probado en Adobe Reader ni en Foxit**, ni con un certificado real de XETID: «Hay que comprobar que Adobe acepta las firmas PAdES de iText junto a las PKCS#7 existentes» (`README.md:151`; `investigacion:572`).
- La interfaz no permite indicar una TSA; no hay B-LT ni B-LTA, ni revocación CRL u OCSP (`README.md:152`).
- **PDF/A:** el PNG de la apariencia lleva transparencia, que no es válida en PDF/A-1 (`README.md:153`; `investigacion:574-576`).
- PDF cifrado: falta un campo para la contraseña de propietario. En páginas rotadas, la orientación de la apariencia no se ha revisado a la vista (`README.md:154`).
- Todas las miniaturas se dibujan al abrir y de forma síncrona; con documentos largos convendría dibujarlas bajo demanda (`README.md:155`; `Firmath.xaml.cs:294`).
- Hay pruebas de interfaz pendientes y MAUI no está escrito (`README.md:156-158`).
- Decisiones abiertas: iText o miPDFlib; si habrá TSA y B-LT; quién mantiene las anclas cubanas; si hace falta PDF/A (`investigacion:594-600`).
- No se verificó si las AC cubanas tienen TSA pública ni qué extensiones y políticas propias usan (`investigacion:559,563`).

**Problemas detectados en esta revisión (no estaban anotados):**
1. **Licencia:** AGPL incompatible con un producto cerrado (sección 2).
2. **Firma siempre con SHA-256**, incluso con claves ECDSA P-384 (`FirmaPdf.cs:199-204`). Los certificados reales de XETID firman con SHA-384 (`README.md:145`). Conviene elegir el hash según la clave (P-384 → SHA-384) para alinearse con XETID y con las recomendaciones de fuerza equivalente.
3. **Sin sello de tiempo, la validez se comprueba en la hora declarada (`/M`)** (`VerificacionPdf.cs:129,133`). Un firmante con un certificado ya vencido o revocado puede fechar la firma en el pasado. El texto lo indica («declarada…»), pero el estado sigue siendo «Válida».
4. **Un `/DSS` en el catálogo anula del todo el aviso de «Cambios posteriores»** (`VerificacionPdf.cs:82-83`). Basta añadir un `/DSS` vacío en una revisión maliciosa para ocultar cambios. Habría que analizar qué cambió en cada revisión (iText tiene validadores para eso).
5. **«Cambios posteriores» = Inválida.** Es más estricto que Adobe, que distingue los cambios permitidos según `/DocMDP` (anotaciones o formularios). Puede dar falsos negativos con PDF rellenados después de firmar.
6. **`IgnoreWrongUsage`** (`VerificacionPdf.cs:278`): acepta certificados sin KeyUsage digitalSignature o nonRepudiation.
7. **Se confía por defecto en el almacén de Windows** (`confiarEnSistema = true`, `VerificacionPdf.cs:61`). Cualquier raíz TLS de Windows haría «Válida» una firma de documento. Hace falta una política explícita.
8. `Comprobar` lanza `InvalidOperationException`, no `FirmathExcepcion` (`FirmaPdf.cs:172,180`), y la interfaz lo muestra como un error genérico (`Firmath.xaml.cs:641-644`).
9. `EsDeRed` reconoce los errores de TSA buscando «TSA» o «timestamp» en el mensaje (`FirmaPdf.cs:147-154`), lo cual es frágil.
10. `HashDocumento` convierte los desplazamientos a `int` y `Verificar` lee el archivo entero en memoria (`VerificacionPdf.cs:69,225-226`). Esto no funciona con archivos mayores de 2 GB y gasta memoria.
11. La traducción de errores trata `NullReferenceException`, `InvalidOperationException` y otras como `PdfDanado` (`EstructuraPdf.cs:78`), lo que puede ocultar fallos propios.
12. El nombre de campo usa la hora local con resolución de segundos. Las colisiones se resuelven con sufijos (`FirmaPdf.cs:127-128`), así que es correcto pero poco descriptivo.
13. El texto por defecto de la apariencia es fijo en español y el formato de fecha también (`FirmaPdf.cs:140`; `VerificacionPdf.cs:63`): **los textos para el usuario están mezclados con el núcleo**.

---

## 8. Recomendaciones para portar a la solución limpia de FIRMATH

Correspondencia con los puertos de `Firmath.Core`:

| Puerto nuevo | Origen en ComiteCelimar | Qué se reutiliza | Qué hay que cambiar |
|---|---|---|---|
| **`IPdfSigner`** | `IFirmaPdf` + `SolicitudFirma` (`FirmaPdf.cs:14-45`) | El contrato (origen y destino distintos, área en puntos con origen arriba, PNG de apariencia, motivo, lugar, fecha, TSA opcional) y las reglas: temporal + comprobación + `Move(overwrite:false)`, rechazo de solapamiento, certificado vigente, nombre de campo único | **Implementación sin iText** (licencia). Pasar `Fecha` a `DateTimeOffset`. Dejar el texto por defecto de la apariencia en la capa de aplicación. Añadir un parámetro de nivel (B-B, B-T, B-LT). Elegir el hash según la clave. Separar la clave privada en un `ISigningKey` o `ISignatureProvider` (abre la puerta a tokens y PKCS#11) |
| **`ISignatureVerifier`** | `IVerificacionPdf` + `FirmaVerificada` (`VerificacionPdf.cs:11-53`) | La tabla de estados y prioridades (sección 4.5), «No comprobada» frente a «Inválida», nivel por `/SubFilter`, «revisión i de n», hora declarada frente a garantizada y hash mostrado | Separar el **resultado de dominio** (enum + datos) de los **textos** (`Palabra`/`Texto`/`Meta`) y de `INotifyPropertyChanged`/`Abierta` (que son de la vista). Corregir los puntos 3-7 de la sección 7. Inyectar el almacén de anclas en lugar de leer una carpeta |
| **`ICertificateStore`** | `Pkcs12` + `IAlmacenSeguro` + `CertificadosFirmath` (`Certificados.cs`, `FirmathCertificados.cs`) | **Casi tal cual:** `LoadPkcs12Collection` con `EphemeralKeySet`, detección de contraseña incorrecta, `ZeroMemory`, «guardar el PFX cifrado y nunca la contraseña», heurística de persona natural o jurídica y vigencia con aviso a 30 días (`FirmathGestion.cs:16-50`) | Mover `AlmacenSeguroDpapi` a Infrastructure.Windows; DPAPI está atado a Windows, así que hace falta otra implementación para MAUI (SecureStorage o Keystore). Cambiar la entropía (hoy lleva «ComiteCelimar»). Guardar los metadatos en un repositorio propio, no en `firmath.json` de ComiteCelimar |
| **`IRevocationChecker`** | No existe (`NoCheck`) | — | Nuevo, con BouncyCastle: `OcspReqGenerator`/`OcspResp` y `X509Crl`. Modo sin conexión con CRL importadas manualmente (la app es offline). Reflejar el resultado en `CertificadoRevocado` y en un estado «revocación no comprobada» |
| **`IPdfPageRenderer`** | `IVisorPdf`/`IDocumentoPdf` + `DocumentoPdfWindows` (`FirmathPdfWindows.cs`) | Patrón Windows.Data.Pdf con `Task.Run(...).GetAwaiter()`, fondo blanco, caché LRU de 48, conversión DIP → pt (×72/96) y códigos de error (0x8007052B) | Hacerlo **asíncrono** en el puerto y devolver bytes o píxeles neutrales, no `BitmapSource`. Dejar las páginas y firmas existentes en un puerto separado (`IPdfStructureReader`) y no en el renderizador. Implementaciones distintas para WinUI (Windows.Data.Pdf) y MAUI Android (`PdfRenderer`) |
| (Dominio) `RectPdf`, `GeometriaPagina` | `Geometria.cs` | **Copiar tal cual** (lógica pura de CropBox y `/Rotate`, con pruebas de ida y vuelta, `PruebasFirmath.cs:319-342`) | Nombres en inglés o español según el glosario |
| (Dominio) errores | `FallaFirmath`/`FirmathExcepcion` (`Errores.cs`) | La lista de fallas | Valorar `Result<T>` en lugar de excepciones. Añadir `RevocacionNoComprobada`, `FormatoNoSoportado`… |
| Pruebas | `Firmath.Core.Tests` | **Copiar** `VerificadorIndependiente` (`Ayudas.cs:95-127`), la generación de PFX autofirmados RSA y ECDSA (`Ayudas.cs:24-40`), las pruebas de manipulación (byte dentro y fuera del ByteRange, relleno, revisión añadida; `PruebasFirmath.cs:181-239`) y la prueba con PDF reales mediante una variable de entorno | Generar los PDF de prueba sin iText (cadenas PDF mínimas a mano, o QuestPDF/PDFsharp solo en las pruebas) |

**Sobre «Infrastructure net10.0 + BouncyCastle» (sin iText):**
- **El CMS y PAdES con BouncyCastle o .NET es la parte fácil y ya tiene código probado:** `SignedCms` + `CmsSigner` + signing-certificate-v2 escrito con `AsnWriter` (≈40 líneas), sin signing-time, y B-T con `Rfc3161TimestampRequest` + `AddUnsignedAttribute` (`investigacion:325-370`). Con BouncyCastle, el equivalente es `CmsSignedDataGenerator` con `SignerInfoGeneratorBuilder`, atributos firmados (`EssCertIDv2`), `TimeStampRequestGenerator` para B-T y `OcspReqGenerator` para la revocación. Todo es MIT.
- **La parte difícil es el PDF:** lector de xref (clásica y en flujo, `/ObjStm`, `/Prev`, reparación), escritor incremental (diccionario `/Sig` con un marcador `/Contents` reservado y `/ByteRange`, widget, XObject de apariencia con imagen y `/SMask`, `/AcroForm /SigFlags 3`, xref del mismo tipo que la original) y cifrado RC4/AES (`investigacion:157-163`). Esfuerzo estimado: **8-14 semanas** (`investigacion:166-175`). Ninguna parte de esto existe en ComiteCelimar: todo lo hacía iText.
- **Opciones para no usar iText:**
  - **(a)** Escritor incremental propio con BouncyCastle para el CMS. Es lo que encaja con el plan, pero hay que dimensionarlo.
  - **(b)** miPDFlib (Apache-2.0) [doc CC]: firma, verifica y dibuja, pero es muy nueva.
  - **(c)** iTextSharp.LGPLv2.Core con el CMS de .NET [doc CC]: probada de principio a fin (incremental, B-B, conserva firmas, `Acro6Layers = true`; `investigacion:78,372`). Que la LGPL admita código cerrado con enlace dinámico es una interpretación general, **no verificada** en `CC\docs`; hay que revisar las condiciones. Además arrastra SkiaSharp (`investigacion:34`).
  - **(d)** Licencia comercial de iText: permitiría reutilizar casi todo `Firmath.Core`.
  - Recomendación: decidirlo en un **ADR** antes de escribir Infrastructure.
- **Aunque se escriba un escritor propio**, la investigación aporta el **criterio de aceptación**:
  - la 2.ª firma conserva la 1.ª y el archivo nuevo empieza con los bytes del anterior;
  - atributos PAdES correctos;
  - firmas de otras herramientas intactas, en especial las PKCS#7 ECDSA de XETID;
  - contraste con el verificador independiente;
  - Adobe y Foxit (`investigacion:184-189`; `README.md:151`).
- **Cuidado con:** CropBox distinto de MediaBox y `/Rotate` (ya resuelto en `Geometria.cs`); `/P` del widget, `/DR` y `/DA` (Adobe es estricto); reservar 16-20 KB en `/Contents` si hay sello de tiempo (`investigacion:178-181,592`).

---

## 9. Preguntas abiertas

1. ¿Qué camino de licencia se toma para el PDF: escritor propio, miPDFlib, iTextSharp.LGPLv2.Core o iText comercial? La demo no lo resuelve porque se decidió bajo el criterio de uso personal.
2. ¿Aceptan Adobe Acrobat Reader y Foxit las firmas PAdES generadas, sobre todo junto a las PKCS#7 de XETID? No se ha probado nunca (`README.md:151`).
3. ¿Cuáles son los `.cer` raíz e intermedios oficiales de Softel, Tecnomática, Segurmática, XETID y DATYS, con qué huellas SHA-256, y quién los mantiene? Solo se observó «Autoridad de Certificación Servicio Central Cifrado» como raíz de XETID (`README.md:145`; `investigacion:556,598`).
4. ¿Ofrecen las AC cubanas TSA, OCSP o CRL accesibles? ¿Cómo se distribuyen las CRL sin conexión? No confirmado (`investigacion:558,563`).
5. ¿Qué algoritmos usan realmente los certificados de cada AC (RSA 2048/4096, ECDSA P-384…) y qué hash esperan? XETID usa ECDSA P-384 con SHA-384. Los demás no se han visto.
6. ¿Extensiones o políticas propias de cada AC (KeyUsage, EKU, OID de política) que deban exigirse? No confirmado (`investigacion:559`).
7. ¿Se necesita PDF/A, y por tanto una apariencia sin transparencia? (`README.md:153`).
8. ¿Hace falta B-LT o B-LTA (DSS) en la primera versión del producto?
9. ¿Debe confiar el verificador en el almacén del sistema operativo o solo en las anclas cubanas que trae FIRMATH?
10. Firma de PDF cifrados: ¿se pedirá la contraseña de propietario o se buscará firmar con la de usuario (miPDFlib lo permite) [doc CC]?
11. **No verificado** (no está en `CC\docs` y no se consultó Internet):
    - licencias de xUnit y Microsoft.NET.Test.Sdk;
    - frameworks de destino que incluye BouncyCastle.Cryptography 2.7.0 y si es AOT-compatible para MAUI;
    - condiciones concretas de la LGPL-2.0 de iTextSharp.LGPLv2.Core para un producto cerrado (solo consta «LGPL-2.0-only», `investigacion:99`);
    - precio y condiciones de la licencia comercial de iText;
    - estado actual de miPDFlib después del 12-nov-2026 (`investigacion:202`).
12. No se pudo revisar `Publicacion/Publicacion.rar` (10 MB), que probablemente es la misma publicación comprimida. Tampoco se encontraron PDF ni certificados de muestra en el proyecto.
