using System.Text.Json.Serialization;

namespace PanoramicData.ECharts;

/// <summary>
/// See https://echarts.apache.org/en/api.html#echarts.registerMap
/// </summary>
public class GeoMapDefinition : IMapDefinition
{
	/// <summary>Creates a GeoJSON map definition from a raw JSON string, without special areas.</summary>
	public GeoMapDefinition(string name, string geoData) : this(name, geoData, null)
	{
	}

	/// <summary>Creates a GeoJSON map definition from a raw JSON string.</summary>
	public GeoMapDefinition(string name, string geoData, object? specialAreas)
	{
		Name = name;
		GeoJson = geoData;
		SpecialAreas = specialAreas;
	}

	/// <summary>Creates a GeoJSON map definition from a parsed GeoJSON object, without special areas.</summary>
	public GeoMapDefinition(string name, object geoData) : this(name, geoData, null)
	{
	}

	/// <summary>Creates a GeoJSON map definition from a parsed GeoJSON object.</summary>
	public GeoMapDefinition(string name, object geoData, object? specialAreas)
	{
		Name = name;
		GeoJson = geoData;
		SpecialAreas = specialAreas;
	}

	/// <summary>Creates a GeoJSON map definition from an external data source, without special areas.</summary>
	public GeoMapDefinition(string name, ExternalDataSource dataSource) : this(name, dataSource, null)
	{
	}

	/// <summary>Creates a GeoJSON map definition from an external data source.</summary>
	public GeoMapDefinition(string name, ExternalDataSource dataSource, object? specialAreas)
	{
		Name = name;
		GeoJson = new ExternalDataSourceRef(dataSource);
		SpecialAreas = specialAreas;
	}

	/// <summary>Creates a GeoJSON map definition from an external data source reference, without special areas.</summary>
	public GeoMapDefinition(string name, ExternalDataSourceRef dataSource) : this(name, dataSource, null)
	{
	}

	/// <summary>Creates a GeoJSON map definition from an external data source reference.</summary>
	public GeoMapDefinition(string name, ExternalDataSourceRef dataSource, object? specialAreas)
	{
		Name = name;
		GeoJson = dataSource;
		SpecialAreas = specialAreas;
	}

	/// <summary>Gets the registered map definition type identifier.</summary>
	public string Type => "geoJSON";

	/// <summary>
	/// Map name, referring to map value set in geo component or map.
	/// </summary>
	[JsonPropertyName("mapName")]
	public string Name { get; set; }

	/// <summary>
	/// Data in GeoJson format.
	/// See https://geojson.org/ for more format information.
	/// Can be a JSON string or a parsed object. This key can also be geoJson.
	/// </summary>
	[JsonPropertyName("geoJSON")]
	public object? GeoJson { get; set; }

	/// <summary>
	/// Zoomed part of a specific area in the map for better visual effect.
	/// </summary>
	[JsonPropertyName("specialAreas")]
	public object? SpecialAreas { get; set; }
}
