using Firmath.Presentation.Recientes;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>Almacén de recientes en memoria para las pruebas S3 (la costura de Presentation).</summary>
internal sealed class AlmacenDeRecientesEnMemoria : IRecentDocumentsStore
{
    private List<RecienteDeFirmado> _recientes = [];

    public IReadOnlyList<RecienteDeFirmado> Leer() => _recientes.ToArray();

    public void Guardar(IReadOnlyList<RecienteDeFirmado> recientes) => _recientes = [.. recientes];
}
