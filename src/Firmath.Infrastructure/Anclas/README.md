# Anclas de confianza

Certificados públicos (DER, `.cer`, sin clave privada) de la Infraestructura de Llave Pública de la República de Cuba que Firmath usa para validar cadenas de firma. Ver `docs/adr/0002-*.md` y el ticket `.scratch/firmath-fase-1/issues/03-verificar-en-core.md` (`AnclasIncluidas` los incrusta como recurso al compilar: todo `.cer` de esta carpeta entra solo; los autofirmados son anclas y el resto, intermedios).

Exportados el 2026-11-18 desde el almacén `Cert:\CurrentUser\Root` de un equipo de desarrollo.

| Archivo | Sujeto (CN) | Emisor (CN) | N.º de serie | Válido desde | Válido hasta | SHA-1 | SHA-256 | Autofirmado | Papel |
|---|---|---|---|---|---|---|---|---|---|
| `cu-raiz-servicio-central-cifrado.cer` | Autoridad de Certificación Servicio Central Cifrado (OU=Autoridad Raíz, O=Infraestructura de Llave Pública de la República de Cuba) | Él mismo | `02540BE401` | 2015-12-14 | 2030-12-10 | `67F8589BBB97E438CD307902CB38011246627013` | `97BC06779BBAD0800037667E013D4395BFDFA4F923B81E8F0200E9E9A8A8933F` | Sí | Raíz nacional (ancla) |
| `xetid-ac-empresa-2029.cer` | Autoridad de Certificación de la Empresa XETID (OU=Centro de Ciberseguridad, O=Unión de Industrias Militares/XETID) | Autoridad de Certificación Servicio Central Cifrado | `00D88851D401` | 2024-04-25 | 2029-04-24 | `9004A3F55C0BC544149BC845EC36053E67C05797` | `86F8B8691EA96D323CF0744EE31D2670638A5802C83E992D0E021BDAD007E5CF` | No | AC subordinada (intermedia) |
| `xetid-ac-certificadora-2026-vencida.cer` | Autoridad Certificadora XETID (OU=XETID, O=Unión de Industrias Militares) | Autoridad de Certificación Servicio Central Cifrado | `04A817C801` | 2016-04-21 | 2026-04-19 | `F739F142839F3DB60406FC1D1971B654DEDDB50A` | `0D60BCEC3ADAF7C6A5B201E8F0A88388DAFCF284FCEE825CF8AEFBB12A950C3D` | No | AC subordinada (intermedia, **vencida**; se conserva para validar firmas antiguas) |

Todos son RSA con firma `sha512RSA` y `BasicConstraints: CA=true`, sin restricción de longitud de ruta.

## Cadena

Las dos AC de XETID cuelgan directamente de la raíz nacional: su emisor coincide con el sujeto de la raíz y su `AuthorityKeyIdentifier` (`0a99a2e6…87631e91`) es el `SubjectKeyIdentifier` de la raíz. Comprobado además con `X509Chain` (sin revocación, a una fecha dentro de su validez):

```
xetid-ac-empresa-2029            ─┐
                                  ├─> cu-raiz-servicio-central-cifrado (autofirmado)
xetid-ac-certificadora-2026-vencida ─┘
```

Aunque en Windows estaban instaladas en el almacén *Raíz*, las de XETID **no** son raíces: deben tratarse como intermedios. La única ancla real es la raíz nacional.

## Añadir más intermedios

Para incorporar las AC de Softel, Tecnomática, Segurmática, DATYS u otras:

1. Obtener su certificado público en DER (`.cer`, nunca `.p12`/`.pfx`).
2. Soltarlo en esta carpeta con nombre en minúsculas sin espacios: `<entidad>-<descripcion>.cer` (p. ej. `softel-ac-2028.cer`).
3. Comprobar que su emisor/AKI apunta a la raíz nacional (o a otro intermedio ya presente).
4. Añadir su fila a la tabla anterior.

Si se exporta desde Windows: `Export-Certificate -Cert Cert:\CurrentUser\Root\<huella> -FilePath <archivo>.cer -Type CERT`.
