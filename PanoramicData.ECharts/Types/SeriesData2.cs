using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Text.Json;

namespace PanoramicData.ECharts;

/// <summary>
/// Represents a two-element data point in an ECharts series, holding two typed values serialized as a JSON array.
/// </summary>
/// <typeparam name="T1">The type of the first data value.</typeparam>
/// <typeparam name="T2">The type of the second data value.</typeparam>
public struct SeriesData<T1, T2> : IEquatable<SeriesData<T1, T2>>
{
	/// <summary>Creates a <see cref="SeriesData{T1, T2}"/> with two values.</summary>
	/// <param name="value1">The first value.</param>
	/// <param name="value2">The second value.</param>
	public SeriesData(T1? value1, T2? value2)
	{
		Value1 = value1;
		Value2 = value2;
	}

	/// <summary>Gets or sets the first data value.</summary>
	public T1? Value1 { get; set; }

	/// <summary>Gets or sets the second data value.</summary>
	public T2? Value2 { get; set; }

	/// <inheritdoc/>
	public readonly bool Equals(SeriesData<T1, T2> other)
		=> EqualityComparer<T1?>.Default.Equals(Value1, other.Value1)
		&& EqualityComparer<T2?>.Default.Equals(Value2, other.Value2);

	/// <inheritdoc/>
	public override readonly bool Equals(object? obj) => obj is SeriesData<T1, T2> other && Equals(other);

	/// <inheritdoc/>
	public override readonly int GetHashCode() => HashCode.Combine(Value1, Value2);

	/// <summary>Determines whether two <see cref="SeriesData{T1, T2}"/> values are equal.</summary>
	public static bool operator ==(SeriesData<T1, T2> left, SeriesData<T1, T2> right) => left.Equals(right);

	/// <summary>Determines whether two <see cref="SeriesData{T1, T2}"/> values differ.</summary>
	public static bool operator !=(SeriesData<T1, T2> left, SeriesData<T1, T2> right) => !left.Equals(right);
}

/// <summary>JSON converter for <see cref="SeriesData{T1, T2}"/> that serializes as a two-element JSON array.</summary>
public class SeriesDataConverter<T1, T2> : JsonConverter<SeriesData<T1, T2>>
{
	/// <inheritdoc/>
	public override SeriesData<T1, T2> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotImplementedException("Deserialization is not implemented for SeriesData<T1, T2>.");

	/// <inheritdoc/>
	public override void Write(Utf8JsonWriter writer, SeriesData<T1, T2> value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();

		if (value.Value1 is null) // NOSONAR S2955
		{
			writer.WriteNullValue();
		}
		else
		{
			JsonSerializer.Serialize(writer, value.Value1, options);
		}

		if (value.Value2 is null) // NOSONAR S2955
		{
			writer.WriteNullValue();
		}
		else
		{
			JsonSerializer.Serialize(writer, value.Value2, options);
		}

		writer.WriteEndArray();
	}
}