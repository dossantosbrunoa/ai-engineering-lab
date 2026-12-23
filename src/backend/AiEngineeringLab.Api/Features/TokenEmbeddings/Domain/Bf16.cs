using System.Numerics;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>
/// bfloat16 (BF16), the format the checkpoint stores its weights in: the upper 16 bits of an IEEE 754 float32.
/// Widening only appends 16 zero bits, so every BF16 value, including ±0, ±infinity, NaN and subnormal numbers,
/// becomes exactly the same value as a float32. The lab keeps the weights as BF16 and widens them for the arithmetic.
/// </summary>
public static class Bf16
{
    public static float ToSingle(ushort bits) => BitConverter.Int32BitsToSingle(bits << 16);

    /// <summary>
    /// Widens many values at once: each block of 16-bit values becomes two blocks of 32-bit values, shifted left by 16
    /// bits. The result is bit for bit the same as <see cref="ToSingle"/> on each value (tested). Done in blocks because
    /// this runs for every weight on every calculation; one call per value made a Debug build too slow for the time limit.
    /// </summary>
    public static void Widen(ReadOnlySpan<ushort> source, Span<float> destination)
    {
        if (destination.Length < source.Length) throw new ArgumentException("The destination is too short.", nameof(destination));
        var i = 0;
        var block = Vector<ushort>.Count;
        var half = Vector<uint>.Count;
        for (; i <= source.Length - block; i += block)
        {
            Vector.Widen(new Vector<ushort>(source[i..]), out var low, out var high);
            Vector.AsVectorSingle(Vector.ShiftLeft(low, 16)).CopyTo(destination[i..]);
            Vector.AsVectorSingle(Vector.ShiftLeft(high, 16)).CopyTo(destination[(i + half)..]);
        }
        for (; i < source.Length; i++) destination[i] = ToSingle(source[i]);
    }

    public static float[] Widen(ReadOnlySpan<ushort> source)
    {
        var result = new float[source.Length];
        Widen(source, result);
        return result;
    }
}
