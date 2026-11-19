namespace Firmath.Core.Pdf;

/// <summary>Resultado de abrir un PDF: con <see cref="Fallo"/> null, se abrió bien.</summary>
public sealed record ResultadoDeApertura(FalloPdf? Fallo);

/// <summary>
/// Caso de uso AbrirPdf: abre el PDF que el usuario eligió y dice por qué no se puede, sin textos de interfaz.
/// Un PDF que el motor tuvo que reparar cuenta como dañado: no se firma ni se verifica.
/// </summary>
public sealed class AbrirPdf(IPdfEngine motor)
{
    /// <param name="ruta">El PDF.</param>
    /// <param name="contrasenaPdf">La contraseña de apertura, si el usuario la escribió.</param>
    public ResultadoDeApertura Ejecutar(string ruta, string? contrasenaPdf)
    {
        try
        {
            return new(motor.Abrir(ruta, contrasenaPdf).Reparado ? FalloPdf.Danado : null);
        }
        catch (PdfEngineException ex)
        {
            return new(ex.Fallo);
        }
    }
}
