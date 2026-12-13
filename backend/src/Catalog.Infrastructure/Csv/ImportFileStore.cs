using Catalog.Application.BulkLoads;
using Catalog.Application.Options;
using Microsoft.Extensions.Options;

namespace Catalog.Infrastructure.Csv;

/// <summary>Carpeta configurada; en Docker Compose, un volumen que montan todas las réplicas.</summary>
public sealed class ImportFileStore(IOptions<BulkLoadOptions> options) : IImportFileStore
{
    /// <summary>El nombre lo genera el sistema: el del usuario no llega al disco.</summary>
    public async Task<string> SaveAsync(Stream content, CancellationToken ct)
    {
        var name = $"{Guid.NewGuid():N}.dat";
        Directory.CreateDirectory(options.Value.ImportDirectory);
        try
        {
            await using var file = File.Create(PathOf(name));
            await content.CopyToAsync(file, ct);
        }
        catch
        {
            Delete(name);
            throw;
        }

        return name;
    }

    public void Delete(string filePath) => File.Delete(PathOf(filePath));

    public string PathOf(string filePath) =>
        Path.Combine(options.Value.ImportDirectory, Path.GetFileName(filePath));
}
