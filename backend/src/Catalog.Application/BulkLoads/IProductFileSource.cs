namespace Catalog.Application.BulkLoads;

/// <summary>Fuente de productos que sale de un archivo subido (R34F, R34NF).</summary>
public interface IProductFileSource : IProductSource
{
    bool Accepts(string fileName);

    /// <summary>Recorre el archivo completo: cuenta sus registros o explica por qué no sirve.</summary>
    Task<FileInspection> InspectAsync(string filePath, CancellationToken ct);
}

/// <summary><see cref="Problem"/> es nulo si el archivo sirve.</summary>
public sealed record FileInspection(int Records, string? Problem = null);

/// <summary>Archivos importados, en un volumen que comparten las réplicas (R24NF).</summary>
public interface IImportFileStore
{
    /// <summary>Guarda el contenido con un nombre nuevo y devuelve su ruta dentro del volumen.</summary>
    Task<string> SaveAsync(Stream content, CancellationToken ct);

    void Delete(string filePath);
}
