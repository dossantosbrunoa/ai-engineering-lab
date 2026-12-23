using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using static AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files.ModelFilesException;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;

/// <summary>
/// Reads tensors from a .safetensors file: an 8-byte little-endian header length, a JSON header that gives each
/// tensor's dtype, shape and byte range, then the raw data. Every range is checked against the file before it is
/// read, and reads are positional (RandomAccess), so several requests can read rows at the same time. The file is
/// never loaded whole: callers read single rows of the embedding table, or the tensors of the layers they run.
/// </summary>
public sealed class SafetensorsReader : IDisposable
{
    private const long MaxHeaderBytes = 100 * 1024 * 1024;

    private readonly SafeFileHandle handle;
    private readonly Dictionary<string, TensorInfo> tensors;
    private readonly long dataStart;

    public sealed record TensorInfo(string Name, string DType, long[] Shape, long Begin, long End);

    private SafetensorsReader(SafeFileHandle handle, Dictionary<string, TensorInfo> tensors, long dataStart)
    {
        this.handle = handle;
        this.tensors = tensors;
        this.dataStart = dataStart;
    }

    public IReadOnlyDictionary<string, TensorInfo> Tensors => tensors;

    public static SafetensorsReader Open(string path)
    {
        // BF16 values are read straight into ushort arrays, which is correct only on little-endian CPUs (ADR-010).
        if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException("The model reader needs a little-endian CPU.");

        var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.RandomAccess);
        try
        {
            var (tensors, dataStart) = ReadHeader(handle);
            return new SafetensorsReader(handle, tensors, dataStart);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    private static (Dictionary<string, TensorInfo> Tensors, long DataStart) ReadHeader(SafeFileHandle handle)
    {
        var fileLength = RandomAccess.GetLength(handle);
        if (fileLength < 8) throw Invalid(Reasons.Header, "The file is shorter than a safetensors header.");

        Span<byte> lengthBytes = stackalloc byte[8];
        ReadExactly(handle, lengthBytes, 0);
        var headerLength = BinaryPrimitives.ReadUInt64LittleEndian(lengthBytes);
        if (headerLength == 0 || headerLength > MaxHeaderBytes || (long)headerLength > fileLength - 8)
            throw Invalid(Reasons.Header, "The header length is not valid.");

        var header = new byte[headerLength];
        ReadExactly(handle, header, 8);
        var dataStart = 8 + (long)headerLength;
        var dataLength = fileLength - dataStart;

        var tensors = new Dictionary<string, TensorInfo>(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(header);
            if (document.RootElement.ValueKind != JsonValueKind.Object) throw Invalid(Reasons.Header, "The header is not a JSON object.");
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Name == "__metadata__") continue;
                var value = property.Value;
                var dtype = value.GetProperty("dtype").GetString() ?? throw Invalid(Reasons.Header, "A tensor has no dtype.");
                var shape = value.GetProperty("shape").EnumerateArray().Select(x => x.GetInt64()).ToArray();
                var offsets = value.GetProperty("data_offsets").EnumerateArray().Select(x => x.GetInt64()).ToArray();
                if (offsets.Length != 2) throw Invalid(Reasons.Header, $"Tensor {property.Name} does not have two data offsets.");
                if (shape.Any(dimension => dimension < 0)) throw Invalid(Reasons.Shape, $"Tensor {property.Name} has a negative dimension.");
                var (begin, end) = (offsets[0], offsets[1]);
                if (begin < 0 || end < begin || end > dataLength)
                    throw Invalid(Reasons.Offset, $"Tensor {property.Name} points outside the file.");
                if (ElementSize(dtype) is { } size && ElementCount(shape) * size != end - begin)
                    throw Invalid(Reasons.Shape, $"Tensor {property.Name} has a byte range that does not match its shape.");
                tensors[property.Name] = new TensorInfo(property.Name, dtype, shape, begin, end);
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw Invalid(Reasons.Header, "The header is not valid JSON in the safetensors layout.");
        }

        return (tensors, dataStart);
    }

    /// <summary>A whole BF16 tensor with exactly this shape, as raw 16-bit values.</summary>
    public ushort[] ReadBf16(string name, params long[] expectedShape)
    {
        var tensor = Require(name, expectedShape);
        var values = new ushort[ElementCount(tensor.Shape)];
        ReadExactly(handle, MemoryMarshal.AsBytes(values.AsSpan()), dataStart + tensor.Begin);
        return values;
    }

    /// <summary>One row of a two-dimensional BF16 tensor, for example the embedding table row of one token ID.</summary>
    public ushort[] ReadBf16Row(string name, long row, long rows, long columns)
    {
        var tensor = Require(name, rows, columns);
        if (row < 0 || row >= rows) throw new ArgumentOutOfRangeException(nameof(row), "The row is outside the tensor.");
        var values = new ushort[columns];
        ReadExactly(handle, MemoryMarshal.AsBytes(values.AsSpan()), dataStart + tensor.Begin + row * columns * sizeof(ushort));
        return values;
    }

    private TensorInfo Require(string name, long[] expectedShape)
    {
        if (!tensors.TryGetValue(name, out var tensor)) throw Invalid(Reasons.Header, $"Tensor {name} is missing.");
        if (tensor.DType != "BF16") throw Invalid(Reasons.DType, $"Tensor {name} is {tensor.DType}, not BF16.");
        if (!tensor.Shape.SequenceEqual(expectedShape)) throw Invalid(Reasons.Shape, $"Tensor {name} does not have the expected shape.");
        return tensor;
    }

    private TensorInfo Require(string name, long rows, long columns) => Require(name, [rows, columns]);

    private static long ElementCount(long[] shape) => shape.Aggregate(1L, (product, dimension) => checked(product * dimension));

    private static int? ElementSize(string dtype) => dtype switch
    {
        "BF16" or "F16" or "I16" or "U16" => 2,
        "F32" or "I32" or "U32" => 4,
        "F64" or "I64" or "U64" => 8,
        "I8" or "U8" or "BOOL" => 1,
        _ => null,
    };

    private static void ReadExactly(SafeFileHandle handle, Span<byte> buffer, long offset)
    {
        while (buffer.Length > 0)
        {
            var read = RandomAccess.Read(handle, buffer, offset);
            if (read == 0) throw Invalid(Reasons.Offset, "The file ended before the expected data.");
            buffer = buffer[read..];
            offset += read;
        }
    }

    public void Dispose() => handle.Dispose();
}
