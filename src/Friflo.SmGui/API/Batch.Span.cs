// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;

// ReSharper disable ReplaceSliceWithRangeIndexer
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui;


public abstract partial class SmBatch
{
    private readonly char[] charBuffer = new char[64];
    
    internal ReadOnlySpan<char> FloatSpan(ReadOnlySpan<char> label, float value, ReadOnlySpan<char> format)
    {
        var sb = StringBuilder();
        sb.Append(label);
        sb.AppendFloat(value, format.IsEmpty ? "F3" : format, formatProvider);
        return sb.Span();
    }
    
    internal ReadOnlySpan<char> DoubleSpan(ReadOnlySpan<char> label, double value, ReadOnlySpan<char> format)
    {
        var sb = StringBuilder();
        sb.Append(label);
        sb.AppendDouble(value, format.IsEmpty ? "F3" : format, formatProvider);
        return sb.Span();
    }
    
    internal ReadOnlySpan<char> IntSpan(ReadOnlySpan<char> label, int value, ReadOnlySpan<char> format)
    {
        var sb = StringBuilder();
        sb.Append(label);
        Span<char> buffer = charBuffer;
        value.TryFormat(buffer, out int charsWritten, format.IsEmpty ? "D" : format, formatProvider);
        sb.Append(buffer.Slice(0, charsWritten));
        return sb.Span();
    }
    
    internal ReadOnlySpan<char> LongSpan(ReadOnlySpan<char> label, long value, ReadOnlySpan<char> format)
    {
        var sb = StringBuilder();
        sb.Append(label);
        Span<char> buffer = charBuffer;
        value.TryFormat(buffer, out int charsWritten, format.IsEmpty ? "D" : format, formatProvider);
        sb.Append(buffer.Slice(0, charsWritten));
        return sb.Span();
    }
}
