namespace Catalog.Application.Auth;

/// <summary>
/// Hash que se verifica cuando el usuario no existe (diseño D6). Se calcula una sola vez, al crear
/// la instancia única, para que ese caso cueste lo mismo que el de un usuario existente.
/// </summary>
public sealed class DecoyPasswordHash(IPasswordHasher hasher)
{
    public string Value { get; } = hasher.Hash(string.Empty);
}
