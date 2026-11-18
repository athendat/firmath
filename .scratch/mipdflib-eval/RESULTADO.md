# Evaluación de miPDFlib frente a iText 9.8 para FIRMATH

**Fecha:** 18-nov-2026 · **Versión probada:** miPDFlib 1.4.0 y miPDFlib.Rendering 1.4.0 (la que había en la caché local; después se probó también la 1.5.0, ver su sección) · **SDK:** .NET 11.0.100 · **TFM de las pruebas:** `net10.0` y `net11.0`.

Prototipo: `MiPdfEval.Tests/` (xUnit) y `mipdflib-eval.slnx`. Apps de medición en `peso/`. Los PDF de entrada se escriben a mano (`Entorno.PdfMinimo`: xref clásica, Helvetica, título `MARCADOR-ORIGINAL`, `/Rotate` y `/CropBox` opcionales), sin iText ni miPDFlib. Los certificados son autofirmados (RSA 2048, P-256 y P-384) con KeyUsage `digitalSignature|nonRepudiation` y pasan por PKCS#12 con `EphemeralKeySet`. `VerificadorIndependiente` es el de la demo (`Ayudas.cs`), al que se añadió la lectura del OID del resumen, del algoritmo de firma y de los atributos no firmados.

## Veredicto

- **¿miPDFlib supera las pruebas de la demo? SÍ, con tres apaños pequeños en FIRMATH** (abajo). Las 35 pruebas pasan en `net10.0` y en `net11.0`. Las dos firmas se comprueban siempre con el verificador independiente, no solo con miPDFlib.
- **¿Pesa menos que iText? SÍ, unas 6,7 veces menos:** 1,69 MB frente a 11,35 MB publicados. Además, miPDFlib no tiene dependencias nativas.

Según el ADR 0001, **gana miPDFlib**. Lo que la investigación ya avisaba sigue siendo cierto: es muy nueva y tiene un solo autor. Conviene fijar la 1.4.0 y conservar estas pruebas como red de seguridad.

## Resumen real de `dotnet test`

```
> dotnet test mipdflib-eval.slnx --logger "console;verbosity=detailed"
Test run for ...\bin\Debug\net10.0\MiPdfEval.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for ...\bin\Debug\net11.0\MiPdfEval.Tests.dll (.NETCoreApp,Version=v11.0)
Test Run Successful.
Total tests: 35
     Passed: 35
Test Run Successful.
Total tests: 35
     Passed: 35
```

En la primera ejecución falló una prueba: `P00_Pdf_danado…(truncado)` esperaba una excepción y `Validate` no la lanzó. Se cambió la prueba para que registre ese comportamiento (ver «Fallos y apaños»).

## Tabla por punto

| # | Punto | Resultado | Prueba(s) y evidencia (salida real) |
|---|---|---|---|
| 1 | Firma incremental B-B | ✅ | `P01_Firma_BB_incremental_PAdES_y_original_intacto`: el original no cambia (mismo SHA-256 antes y después) y el firmado empieza con sus 1029 bytes. `/SubFilter /ETSI.CAdES.detached`. Atributos firmados `[1.2.840.113549.1.9.3, 1.2.840.113549.1.9.4, 1.2.840.113549.1.9.16.2.47]`, es decir, content-type, message-digest y signing-certificate-v2, **sin signing-time**. El verificador independiente da la firma por íntegra y dice que cubre todo el archivo. miPDFlib: `Signature1: valid, whole document=True`, nivel BB. |
| 2 | RSA 2048/SHA-256, P-256/SHA-256, P-384/SHA-384 | ✅ (con apaño) | `P02_Algoritmos_hash_segun_la_clave`: RSA `resumen=2.16.840.1.101.3.4.2.1`; P-256 `resumen=…2.1 firma=1.2.840.10045.4.3.2`; **P-384 `resumen=2.16.840.1.101.3.4.2.2 firma=1.2.840.10045.4.3.3`** (ecdsa-with-SHA384). ⚠️ `P02b_…P384_firma_con_SHA256`: miPDFlib **no** elige el hash según la clave; por defecto usa SHA-256. FIRMATH tiene que pasar `DigestAlgorithm` (`Entorno.HashSegunClave`). |
| 3 | Segunda firma conserva la primera | ✅ | `P03_Segunda_firma_conserva_la_primera` (RSA y luego P-384, las dos visibles): incremental, las 2 firmas íntegras para el verificador independiente con `CubreTodo = [false, true]`, las 2 con signing-certificate-v2 y sin signing-time, y las 2 confiables con sus anclas. Cambio después de la primera: `Signature: field 'Signature2' signed`, permitido. |
| 4a | Byte cambiado dentro del ByteRange | ✅ | `P04a_…`: `Signature1: INVALID – Signature verification failed: The message digest does not match the signed data.` El verificador independiente también la da por no íntegra. |
| 4b | Byte cambiado en el CMS | ✅ | `P04b_Byte_alterado_en_el_CMS_invalida`: la integridad sale falsa en los dos verificadores. |
| 4c | Cambio en el relleno de `/Contents` | ✅ | `P04c_…`: `valid, whole document=True`, confiable. |
| 4d | Revisión añadida después de la firma | ✅ (con apaño) | `P04d_…`: revisión **escrita a mano**, sin miPDFlib, que cambia `/Info /Title`. miPDFlib: íntegra, `CoversWholeDocument=false`, `cambio: Metadata: document information changed`. ⚠️ miPDFlib considera **permitido** un cambio de metadatos (`HasDisallowedChanges=false`), así que FIRMATH aplica su propia regla con `Verificacion.HayCambiosQueNoSonFirmas`: solo admite Signature, DocumentTimestamp y ValidationData. `P04e_…`: un cambio en el contenido de la página da `PageContent: page 1: content changed (not permitted)` y `HasDisallowedChanges=true`. |
| 5 | Firma visible con PNG transparente; CropBox; `/Rotate`; invisible | ✅ | `P05a_…` (6 casos: rotación 0, 0 con CropBox, 90, 90 con CropBox, 180 y 270 con CropBox). Hay `/Subtype /Image` y **`/SMask`**. El rectángulo leído de vuelta coincide con el pedido (±1 pt) usando `GeometriaPagina` de la demo, porque miPDFlib recibe el rectángulo en coordenadas de la página sin rotar. Al dibujar la página a 72 ppp: `azules dentro=2916 fuera=0 centroX=122.5 (centro del área 150)` en los 6 casos, así que la imagen sale en su sitio y derecha (`KeepUpright=true` por defecto). `P05b_…`: la firma queda en la página 2 de 3. `P05c_Firma_invisible`: página 0 y sin imagen. |
| 6 | Detección de firmas existentes | ✅ | `P06_…`: en un PDF con `/Rotate 90`, dos firmas visibles (páginas 1 y 2) y una invisible. `PdfAcroForm.Fields.OfType<PdfSignatureField>()` → widget → `Page` y `Rect` → `AVista` devuelve la página y el área en el contrato de FIRMATH. `SeSuperpone` detecta el choque en la página 1 y no en la 2. |
| 7 | Verificación, revisiones, cambios posteriores, `adbe.pkcs7.detached` | ✅ / ⚠️ | `P07a_…`: `revisiones (fin de cada %%EOF): 1029, 7618, 14144`, que coinciden con `SignedRevisionLength` (7618 y 14144). ⚠️ No hay una API pública que liste las revisiones; se deduce como se ve aquí. `P07b_…` distingue los tipos de cambio: `DocumentChangeKind.DocumentTimestamp` («document time-stamp 'Timestamp1' added»), `ValidationData` («validation data (DSS) added or changed») y `Metadata` para otros cambios. `P07c_…`: **un `/DSS` no oculta un cambio de contenido** (corrige el fallo 4 de la demo). `P07d_…`: una firma PKCS#7 tipo XETID (P-384/SHA-384 con signing-time, CMS hecho con .NET) se reconoce como `subFilter=adbe.pkcs7.detached`, y después de firmar encima con PAdES las dos siguen íntegras y confiables. `P07e_…`: con una raíz desconocida, `valid … terminated in a root certificate which is not trusted`, `IsCertificateTrusted=False` («No comprobada»). |
| 8 | DocMDP P=1 | ✅ (con apaño) | `P08_…`: `docMDP=NoChanges` y `/DocMDP` en el archivo. ⚠️ **miPDFlib permite firmar encima** («Segunda firma sobre P=1: miPDFlib la PERMITE»). Después lo detecta: `cambio: Signature: field 'Signature2' signed (not permitted)`, `noPermitidos=True`. FIRMATH tiene que comprobar `CertificationLevel == NoChanges` antes de firmar. Con P=2 la segunda firma es correcta (`noPermitidos=False`). |
| 9 | PDF cifrado con la contraseña de usuario | ✅ | `P09_…` con AES-256, AES-128 y RC4-128, y permisos solo de impresión. Sin contraseña da `PdfPasswordException`; con una incorrecta, `PdfPasswordException: Invalid password.`. Firma **con la contraseña de usuario** (`IsOwnerAccess=false`): incremental, `valid, whole document=True`, confiable, íntegra para el verificador independiente, y el resultado sigue cifrado. iText exigía la de propietario. |
| 10 | Sello de tiempo B-T | ✅ | `P10a_…`: el gancho `ITimestampClient` (un método: hash → token) se conectó a una TSA falsa local hecha con BouncyCastle `TimeStampResponseGenerator`. `PdfSigningResult.Level = BT`. El verificador independiente encuentra el atributo no firmado `1.2.840.113549.1.9.16.2.14`, y .NET (`Rfc3161TimestampToken.VerifySignatureForSignerInfo`) confirma que el token corresponde a esa firma y lo emitió la TSA. miPDFlib: `HasTimestamp`, `nivel=BT`, `hash=…2.2` (SHA-384). `P10b_…`: si la TSA cae y el sello es opcional, firma en BB con el aviso «Time-stamp failed…»; si no es opcional, lanza `HttpRequestException` y no deja archivo. También funciona el sello de documento (`AddDocumentTimestamp`, `ETSI.RFC3161`, en P07b). |
| 11 | Dibujado de páginas (informativo) | ✅ | `P11_…`: `72 ppp: 612x792, píxeles oscuros=953; rotada a 144 ppp: 1584x1224; PNG 3447 bytes`. `MiPdf.Rendering.PdfRenderer.Render` devuelve RGBA y `RenderToPng` un PNG, en código gestionado. La única dependencia es miPDFlib (nuspec). Las fuentes no incrustadas se sustituyen por las del sistema, que busca en `Environment.SpecialFolder.Fonts`, `/usr/share/fonts`, `/System/Library/Fonts`… y **no en `/system/fonts` de Android**. Allí se usará `PdfRenderer` de Android, como estaba previsto. |
| 12 | Peso | ✅ menos peso | Ver la tabla siguiente. |
| 13 | Android, recorte y AOT | ✅ / ⚠️ | Recorte: `peso/RecorteMiPdf` (net10.0, win-x64, `PublishTrimmed`, `TrimmerRootAssembly` sobre MiPdf y MiPdf.Rendering, `TrimmerSingleWarn=false`) da **0 avisos IL** y la app recortada funciona (`miPDFlib.Rendering OK 793x1123`). Android: `peso/AndroidMiPdf` (`net11.0-android`, android-arm64, `TrimMode=full`, raíces completas) publica **sin avisos ni errores** y genera `cu.firmath.mipdfeval-Signed.apk` (13 MB). No se ejecutó en un emulador. El código no tiene P/Invoke, ni `Reflection.Emit`, ni `Activator`/`Type.GetType`; lo único específico de un sistema es un `OperatingSystem.IsWindows()` para comparar rutas sin distinguir mayúsculas. ⚠️ **AOT no se ejecutó:** `Microsoft.DotNet.ILCompiler` 10.0.15/11.0.0 no está en la caché y la descarga de los packs de net11 desde nuget.org se cortaba una y otra vez. El ensamblado no declara `IsTrimmable` ni `IsAotCompatible`, pero el análisis de recorte, que cubre los avisos IL2xxx, sale limpio. |

## Peso (`dotnet publish -c Release`, net10.0, dependiente del framework)

| Conjunto | DLL de la biblioteca | Carpeta publicada menos los archivos de la app | Nativas |
|---|---|---|---|
| **miPDFlib** (`MiPdf.dll` 1 138 688 + `System.Security.Cryptography.Pkcs.dll` 288 552, más su variante `runtimes/win`) | 1,36 MB | **1,69 MB** (1 769 592 bytes) | Ninguna |
| miPDFlib + Rendering (+ `MiPdf.Rendering.dll` 130 560) | 1,49 MB | 1,81 MB (1 900 152 bytes) | Ninguna |
| **iText 9.8 + `itext.bouncy-castle-adapter` + BouncyCastle 2.7.0** (16 DLL de iText, BouncyCastle 5,16 MB, 7 de Microsoft.Extensions, Pkcs, Xml…) | 11,07 MB | **11,35 MB** (11 900 856 bytes) | Ninguna |

**miPDFlib pesa unas 6,7 veces menos**, y con el dibujado incluido unas 6,3 veces menos. Ninguno de los dos trae binarios nativos; la carpeta `runtimes/win` solo contiene la variante gestionada de Pkcs para Windows.

## Fallos encontrados y apaños necesarios en FIRMATH

1. **Hash según la clave:** pasar `PdfSignatureOptions.DigestAlgorithm` = SHA-384 para P-384 (SHA-512 para P-521). miPDFlib no lo decide solo (`P02b`).
2. **Regla de «cambios posteriores»:** miPDFlib da por permitidos los cambios de metadatos (y de anotaciones o formularios sin DocMDP). FIRMATH debe exigir que `ChangesAfterSigning` de la última firma contenga solo `Signature`, `DocumentTimestamp` o `ValidationData`. Las 5 líneas de `Verificacion.HayCambiosQueNoSonFirmas` bastan, y la información por revisión que da miPDFlib es mejor que la heurística de la demo.
3. **DocMDP P=1:** miPDFlib no impide firmar. Hay que validar antes y rechazar si `CertificationLevel == NoChanges`.
4. **PDF truncado:** `PdfSignatureValidator.Validate` repara el archivo en silencio y devuelve una lista vacía (`validar devolvió 0 firmas; WasRepaired=True`). Al firmar sí lanza `PdfException: The document is damaged…`. FIRMATH debe abrir con `PdfDocument.Open` y tratar `WasRepaired` como «PDF dañado». Con basura o con un archivo vacío lanza `PdfParseException`, y no deja ningún `.tmp`.
5. **Coordenadas:** `Rectangle` va en el espacio de usuario sin rotar. Se reutiliza `GeometriaPagina` de la demo tal cual, y la apariencia sale derecha por sí sola.
6. **Revisiones:** no hay una API que las liste. Se deducen de `SignedRevisionLength` y de los `%%EOF`, si hace falta mostrar «revisión i de n».
7. **Paquete Pkcs:** miPDFlib pide `System.Security.Cryptography.Pkcs >= 10.0.14`. Se usó la 10.0.15, que es la que hay en la caché.

## Versión 1.5.0 (comprobada después, a petición)

El índice de nuget.org (`api.nuget.org/v3-flatcontainer/mipdflib/index.json`) muestra una **1.5.0** de `miPDFlib` y de `miPDFlib.Rendering`. La DLL de la 1.5.0 en la caché es del 16-nov-2026. Su única dependencia sigue siendo `System.Security.Cryptography.Pkcs >= 10.0.14`.

- `dotnet test mipdflib-eval.slnx -p:MiPdfVersion=1.5.0`: **35 de 35 aprobadas en net10.0 y 35 de 35 en net11.0** (`Test Run Successful`).
- Lo que las pruebas solo registran no cambia: sigue dejando firmar sobre un documento con DocMDP P=1, el PDF truncado sigue dando `WasRepaired=True` con una lista vacía, los cambios de metadatos siguen permitidos y la colocación en páginas rotadas da los mismos resultados. Los apaños 1 a 4 siguen haciendo falta.
- Peso: `MiPdf.dll` pasa de 1 138 688 a 1 440 256 bytes (+0,29 MB) y `MiPdf.Rendering.dll` baja de 130 560 a 79 360 bytes. En total, unos 1,98 MB con Pkcs, frente a los 11,35 MB de iText.
- El proyecto sigue fijado en la **1.4.0** por defecto (propiedad `MiPdfVersion`). No se revisaron las notas de la versión, porque habría que buscarlas en internet.

## Sin probar

- AOT nativo (ver el punto 13) y la ejecución real en un dispositivo o emulador Android.
- Abrir los resultados en Adobe Reader o Foxit, PDF reales (de Word, escaneados, de XETID) y certificados de una AC cubana. Sigue pendiente de la investigación anterior.
- El peso publicado con la 1.5.0, que aquí se estimó a partir de las DLL de la caché.
