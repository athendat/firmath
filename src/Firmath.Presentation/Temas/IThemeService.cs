namespace Firmath.Presentation.Temas;

/// <summary>El tema de la app que elige el usuario en Ajustes.</summary>
public enum Tema
{
    /// <summary>Sigue el tema claro u oscuro del sistema (por defecto).</summary>
    DelSistema,

    /// <summary>Papel.</summary>
    Claro,

    /// <summary>Papel nocturno.</summary>
    Oscuro,
}

/// <summary>Aplica el tema a la app. El PDF siempre se ve con su color real.</summary>
public interface IThemeService
{
    /// <summary>El tema elegido.</summary>
    Tema Actual { get; }

    /// <summary>Aplica <paramref name="tema"/> en caliente a todas las ventanas.</summary>
    void Aplicar(Tema tema);
}
