using System.Text;

namespace Catalog.Infrastructure.Csv;

/// <summary>El archivo no es un CSV legible.</summary>
public sealed class CsvFormatException(string message) : Exception(message);

/// <summary>Un registro y la línea del archivo donde empieza, desde 1.</summary>
public sealed record CsvRecord(int Line, IReadOnlyList<string> Fields);

/// <summary>
/// Lector de CSV (RFC 4180, coma, UTF-8) en flujo: en memoria solo está el registro en curso, con
/// tope de tamaño para que unas comillas sin cerrar no carguen el archivo completo (R27NF).
/// </summary>
public sealed class CsvReader(Stream content) : IDisposable
{
    public const int MaxRecordLength = 64 * 1024;

    private readonly StreamReader _input = new(
        content,
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
        detectEncodingFromByteOrderMarks: false);

    private readonly char[] _buffer = new char[4096];
    private readonly StringBuilder _field = new();
    private int _length;
    private int _position;
    private int _line = 1;
    private bool _started;

    /// <summary>El siguiente registro, o null al final. Las líneas en blanco se saltan.</summary>
    public async ValueTask<CsvRecord?> ReadAsync(CancellationToken ct)
    {
        var fields = new List<string>();
        var line = _line;
        var size = 0;
        var quoted = false;
        var closed = false;
        _field.Clear();

        while (true)
        {
            if (_position == _length && !await FillAsync(ct))
            {
                if (quoted)
                {
                    throw new CsvFormatException($"Comillas sin cerrar desde la línea {line}.");
                }

                return fields.Count == 0 && _field.Length == 0 && !closed ? null : Record(line, fields);
            }

            var character = _buffer[_position++];
            if (character == '\0')
            {
                throw new CsvFormatException("El archivo no es de texto.");
            }

            if (++size > MaxRecordLength)
            {
                throw new CsvFormatException($"El registro de la línea {line} es demasiado largo.");
            }

            if (character == '\n')
            {
                _line++;
            }

            if (quoted)
            {
                if (character != '"')
                {
                    _field.Append(character);
                }
                else if ((_position < _length || await FillAsync(ct)) && _buffer[_position] == '"')
                {
                    _field.Append(_buffer[_position++]);
                }
                else
                {
                    (quoted, closed) = (false, true);
                }
            }
            else if (character == ',')
            {
                fields.Add(_field.ToString());
                _field.Clear();
                closed = false;
            }
            else if (character == '\n')
            {
                if (fields.Count > 0 || _field.Length > 0 || closed)
                {
                    return Record(line, fields);
                }

                (line, size) = (_line, 0);
            }
            else if (character != '\r')
            {
                if (closed)
                {
                    throw new CsvFormatException($"Texto después de unas comillas en la línea {line}.");
                }

                if (character == '"' && _field.Length == 0)
                {
                    quoted = true;
                }
                else
                {
                    _field.Append(character);
                }
            }
        }
    }

    public void Dispose() => _input.Dispose();

    private CsvRecord Record(int line, List<string> fields)
    {
        fields.Add(_field.ToString());
        _field.Clear();
        return new(line, fields);
    }

    private async ValueTask<bool> FillAsync(CancellationToken ct)
    {
        try
        {
            _length = await _input.ReadAsync(_buffer.AsMemory(), ct);
        }
        catch (DecoderFallbackException)
        {
            throw new CsvFormatException("El archivo no está en UTF-8.");
        }

        _position = 0;
        if (!_started && _length > 0)
        {
            _started = true;
            if (_buffer[0] == '\uFEFF')
            {
                _position = 1;
                return _position < _length || await FillAsync(ct);
            }
        }

        return _length > 0;
    }
}
