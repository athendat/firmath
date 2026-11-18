using Firmath.Core.Certificados;

namespace Firmath.Pruebas.Comun;

/// <summary>El almacén de certificados de las pruebas S1 y S3: en memoria, sin DPAPI ni disco.</summary>
public sealed class AlmacenDeCertificadosEnMemoria : ICertificateStore
{
    private readonly List<CertificadoGuardado> _guardados = [];

    public IReadOnlyList<CertificadoGuardado> Listar() => [.. _guardados];

    public void Guardar(CertificadoGuardado certificado)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        Quitar(certificado.Datos.Huella);
        _guardados.Add(certificado);
    }

    public void Quitar(string huella) => _guardados.RemoveAll(c => c.Datos.Huella == huella);
}
