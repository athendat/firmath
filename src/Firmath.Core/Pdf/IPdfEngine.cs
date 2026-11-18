namespace Firmath.Core.Pdf;

/// <summary>
/// Puerto del motor PDF (ADR 0003). Solo informa de hechos y ejecuta operaciones
/// de bajo nivel; las decisiones de FIRMATH viven en los casos de uso de Core.
/// Las operaciones se añaden a partir del ticket 02.
/// </summary>
public interface IPdfEngine;
