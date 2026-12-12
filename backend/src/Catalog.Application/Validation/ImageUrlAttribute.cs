using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Validation;

/// <summary>Imagen como ruta relativa que empieza con «/» o URL http o https (S-04).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ImageUrlAttribute : ValidationAttribute
{
    public ImageUrlAttribute()
        : base("El campo {0} debe ser una ruta que empiece con «/» o una URL http o https.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string url || url.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)))
        {
            return false;
        }

        if (url.StartsWith('/'))
        {
            // «//host» y «/\host» apuntan a otro servidor: no son rutas relativas.
            return url.Length == 1 || url[1] is not ('/' or '\\');
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
