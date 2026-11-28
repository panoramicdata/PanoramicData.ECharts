using System.Text.Json;
using System.Text.Json.Serialization;

namespace PanoramicData.ECharts;

/// <summary>
/// External data source fetched inside the browser, not in the server
/// 
/// See https://developer.mozilla.org/en-US/docs/Web/API/Fetch_API/Using_Fetch
/// https://developer.mozilla.org/en-US/docs/Web/API/fetch
/// </summary>
public class ExternalDataSource
{
	/// <summary>Creates an <see cref="ExternalDataSource"/> with just a URL.</summary>
	/// <param name="url">The URL of the data source.</param>
	public ExternalDataSource(string url)
	{
		FetchId = EChartBase.GenerateRandomId();
		Url = url;
	}

	/// <summary>Creates an <see cref="ExternalDataSource"/> with a URL and a fetch mode.</summary>
	/// <param name="url">The URL of the data source.</param>
	/// <param name="fetchAs">How to interpret the fetched data.</param>
	public ExternalDataSource(string url, ExternalDataFetchAs fetchAs) : this(url, fetchAs, null, null, null, null)
	{
	}

	/// <summary>Creates an <see cref="ExternalDataSource"/> with a URL, a fetch mode and a data path.</summary>
	/// <param name="url">The URL of the data source.</param>
	/// <param name="fetchAs">How to interpret the fetched data.</param>
	/// <param name="path">Optional path to a property within the returned JSON.</param>
	public ExternalDataSource(string url, ExternalDataFetchAs fetchAs, string? path) : this(url, fetchAs, path, null, null, null)
	{
	}

	/// <summary>Creates an <see cref="ExternalDataSource"/> with a URL, a fetch mode, a data path and fetch options.</summary>
	/// <param name="url">The URL of the data source.</param>
	/// <param name="fetchAs">How to interpret the fetched data.</param>
	/// <param name="path">Optional path to a property within the returned JSON.</param>
	/// <param name="options">Optional fetch options (headers, method, etc.).</param>
	public ExternalDataSource(string url, ExternalDataFetchAs fetchAs, string? path, FetchOptions? options) : this(url, fetchAs, path, options, null, null)
	{
	}

	/// <summary>Creates an <see cref="ExternalDataSource"/> with a URL, a fetch mode, a data path, fetch options and an after-load function.</summary>
	/// <param name="url">The URL of the data source.</param>
	/// <param name="fetchAs">How to interpret the fetched data.</param>
	/// <param name="path">Optional path to a property within the returned JSON.</param>
	/// <param name="options">Optional fetch options (headers, method, etc.).</param>
	/// <param name="afterLoad">Optional registered JavaScript function (see <see cref="JavascriptFunction.Registered"/>) to transform data after loading.</param>
	public ExternalDataSource(string url, ExternalDataFetchAs fetchAs, string? path, FetchOptions? options, JavascriptFunction? afterLoad) : this(url, fetchAs, path, options, afterLoad, null)
	{
	}

	/// <summary>Creates an <see cref="ExternalDataSource"/> with a URL and full configuration.</summary>
	/// <param name="url">The URL of the data source.</param>
	/// <param name="fetchAs">How to interpret the fetched data.</param>
	/// <param name="path">Optional path to a property within the returned JSON.</param>
	/// <param name="options">Optional fetch options (headers, method, etc.).</param>
	/// <param name="afterLoad">Optional registered JavaScript function (see <see cref="JavascriptFunction.Registered"/>) to transform data after loading.</param>
	/// <param name="fetchId">Optional unique identifier; auto-generated if not provided.</param>
	public ExternalDataSource(string url, ExternalDataFetchAs fetchAs, string? path, FetchOptions? options, JavascriptFunction? afterLoad, string? fetchId)
	{
		FetchId = fetchId ?? EChartBase.GenerateRandomId();
		Url = url;
		FetchAs = fetchAs;
		Path = path;
		Options = options;
		AfterLoad = afterLoad;
	}

	/// <summary>
	/// A unique identifier.
	/// </summary>
	public string FetchId { get; }

	/// <summary>
	/// URL of the datasource
	/// </summary>
	public string Url { get; }

	/// <summary>
	/// Determines how the returned data is interpreted.
	/// Default = json
	/// </summary>
	public ExternalDataFetchAs FetchAs { get; set; } = ExternalDataFetchAs.Json;

	/// <summary>
	/// Optional object path in the returned JSON.
	/// Currently only simple expressions are supported, not full JsonPath expressions.
	/// </summary>
	public string? Path { get; set; }

	/// <summary>
	/// A function executed after the data is loaded, allowing the data to be manipulated.
	/// Function signature: function (data). Register it in the browser and reference it with <see cref="JavascriptFunction.Registered"/>.
	/// The function must return the manipulated data object.
	/// 
	/// The function is evaluated AFTER the Path expression.
	/// </summary>
	public JavascriptFunction? AfterLoad { get; set; }

	/// <summary>
	/// Additional options passed to the fetch command
	/// </summary>
	public FetchOptions? Options { get; set; }
}

/// <summary>JSON converter for <see cref="ExternalDataSource"/>. Direct serialization is not supported; use <see cref="ExternalDataSourceRef"/> instead.</summary>
public class ExternalDataSourceConverter : JsonConverter<ExternalDataSource>
{
	internal ExternalDataSourceConverter()
	{
	}

	/// <inheritdoc/>
	public override ExternalDataSource Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotImplementedException("Deserialization is not implemented for ExternalDataSource.");

	/// <inheritdoc/>
	public override void Write(Utf8JsonWriter writer, ExternalDataSource value, JsonSerializerOptions options) => throw new InvalidOperationException("ExternalDataSource cannot be serialized, please use ExternalDataSourceRef");
}