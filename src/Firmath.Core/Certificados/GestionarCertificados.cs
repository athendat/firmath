// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Certificados;

/// <summary>Un certificado recordado: su .p12 tal cual (sigue cifrado con su contraseña, que nunca se guarda) y sus datos.</summary>
public sealed record CertificadoGuardado(DatosDelCertificado Datos, byte[] Pkcs12, bool Predeterminado);

/// <summary>Dónde se recuerdan los certificados. En Windows, cifrados además con DPAPI (Windows.Common).</summary>
public interface ICertificateStore
{
    IReadOnlyList<CertificadoGuardado> Listar();

    /// <summary>Guarda el certificado, o lo reemplaza si ya había uno con la misma huella.</summary>
    void Guardar(CertificadoGuardado certificado);

    void Quitar(string huella);
}

/// <summary>Estado de un certificado recordado, según la fecha de hoy.</summary>
public enum EstadoDeCertificado { Vigente, VencePronto, Vencido }

/// <summary>Un certificado recordado con su estado.</summary>
public sealed record CertificadoListado(CertificadoGuardado Guardado, EstadoDeCertificado Estado)
{
    public DatosDelCertificado Datos => Guardado.Datos;

    public bool Predeterminado => Guardado.Predeterminado;
}

/// <summary>Caso de uso GestionarCertificados: listar los certificados recordados, elegir el predeterminado y quitarlos.</summary>
public sealed class GestionarCertificados(ICertificateStore almacen, IClock reloj)
{
    /// <summary>Días o menos que faltan para que un certificado pase a «Vence pronto».</summary>
    public const int DiasDeAviso = 30;

    /// <summary>Se avisa cuando cambian los certificados recordados o su predeterminado (la tarjeta de la barra lo escucha).</summary>
    public event EventHandler? Cambiado;

    public IReadOnlyList<CertificadoListado> Listar() =>
        [.. almacen.Listar().Select(g => new CertificadoListado(g, EstadoDe(g.Datos)))];

    /// <summary>El certificado predeterminado, o null si no hay ninguno recordado.</summary>
    public CertificadoListado? Predeterminado() => Listar().FirstOrDefault(c => c.Predeterminado);

    /// <summary>El predeterminado que no ha vencido, o null si no hay ninguno (sin predeterminado o vencido).</summary>
    public CertificadoListado? UsableDefault() =>
        Listar().FirstOrDefault(c => c.Predeterminado && c.Estado != EstadoDeCertificado.Vencido);

    /// <summary>Recuerda el certificado. Es el predeterminado si aún no había otro.</summary>
    public void Recordar(byte[] pkcs12, DatosDelCertificado datos)
    {
        ArgumentNullException.ThrowIfNull(pkcs12);
        ArgumentNullException.ThrowIfNull(datos);
        var hayPredeterminado = almacen.Listar().Any(g => g.Predeterminado && g.Datos.Huella != datos.Huella);
        almacen.Guardar(new CertificadoGuardado(datos, pkcs12, !hayPredeterminado));
        Cambiado?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Marca un certificado como predeterminado. Uno vencido no se puede marcar.</summary>
    public void MarcarPredeterminado(string huella)
    {
        ArgumentNullException.ThrowIfNull(huella);
        var guardados = almacen.Listar();
        if (guardados.FirstOrDefault(g => g.Datos.Huella == huella) is not { } elegido
            || EstadoDe(elegido.Datos) == EstadoDeCertificado.Vencido)
        {
            return;
        }

        foreach (var g in guardados.Where(g => g.Predeterminado && g.Datos.Huella != huella))
        {
            almacen.Guardar(g with { Predeterminado = false });
        }

        almacen.Guardar(elegido with { Predeterminado = true });
        Cambiado?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Quita un certificado. Si era el predeterminado, la marca pasa al primero que siga sirviendo.</summary>
    public void Quitar(string huella)
    {
        ArgumentNullException.ThrowIfNull(huella);
        var eraPredeterminado = almacen.Listar().Any(g => g.Datos.Huella == huella && g.Predeterminado);
        almacen.Quitar(huella);
        if (eraPredeterminado
            && almacen.Listar().FirstOrDefault(g => EstadoDe(g.Datos) != EstadoDeCertificado.Vencido) is { } siguiente)
        {
            almacen.Guardar(siguiente with { Predeterminado = true });
        }

        Cambiado?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>El estado de un certificado hoy, esté o no recordado.</summary>
    public EstadoDeCertificado EstadoDe(DatosDelCertificado datos)
    {
        var ahora = reloj.Ahora;
        if (datos.ValidoHasta < ahora)
        {
            return EstadoDeCertificado.Vencido;
        }

        return datos.ValidoHasta <= ahora.AddDays(DiasDeAviso) ? EstadoDeCertificado.VencePronto : EstadoDeCertificado.Vigente;
    }
}
