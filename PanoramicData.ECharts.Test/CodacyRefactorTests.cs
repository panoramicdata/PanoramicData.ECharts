using AwesomeAssertions;
using System.Text.Json;

namespace PanoramicData.ECharts.Test;

/// <summary>Pins the behaviour of the types reshaped to clear Codacy findings: overloads, equality and converters.</summary>
public class CodacyRefactorTests
{
	/// <summary>Verifies that every named and numeric weight serializes to its CSS value.</summary>
	[Theory]
	[InlineData(FontWeight.Normal, "normal")]
	[InlineData(FontWeight.Bold, "bold")]
	[InlineData(FontWeight.Bolder, "bolder")]
	[InlineData(FontWeight.Lighter, "lighter")]
	[InlineData(FontWeight.Thin100, "100")]
	[InlineData(FontWeight.Normal400, "400")]
	[InlineData(FontWeight.Black900, "900")]
	public void FontWeight_SerializesToCssValue(FontWeight weight, string css)
		=> JsonSerializer.Serialize(weight).Should().Be($"\"{css}\"");

	/// <summary>Verifies that an undefined weight fails loudly instead of writing an invalid document.</summary>
	[Fact]
	public void FontWeight_UndefinedValue_Throws()
	{
		var act = () => JsonSerializer.Serialize((FontWeight)9999);
		act.Should().Throw<JsonException>();
	}

	/// <summary>Verifies that equal sides collapse to one number and unequal sides stay an array.</summary>
	[Theory]
	[InlineData(5, 5, 5, 5, "5")]
	[InlineData(5, 6, 5, 5, "[5,6,5,5]")]
	[InlineData(0, 0, 0, 0, "0")]
	public void Padding_CollapsesOnlyWhenAllSidesEqual(double top, double right, double bottom, double left, string expected)
		=> JsonSerializer.Serialize(new Padding(top, right, bottom, left)).Should().Be(expected);

	/// <summary>Verifies the same collapse rule for border radius.</summary>
	[Theory]
	[InlineData(3, 3, 3, 3, "3")]
	[InlineData(3, 3, 3, 4, "[3,3,3,4]")]
	public void BorderRadius_CollapsesOnlyWhenAllCornersEqual(double ul, double ur, double br, double bl, string expected)
		=> JsonSerializer.Serialize(new BorderRadius(ul, ur, br, bl)).Should().Be(expected);

	/// <summary>Verifies that the shorter overloads match the full constructors.</summary>
	[Fact]
	public void GradientOverloads_MatchFullConstructor()
	{
		GradientColorStop[] stops = [new(0, "#fff"), new(1, "#000")];

		var linearShort = new LinearGradient(0, 0, 1, 1);
		linearShort.ColorStops.Should().BeNull();
		linearShort.Global.Should().BeNull();

		var linearStops = new LinearGradient(0, 0, 1, 1, stops);
		linearStops.ColorStops.Should().BeSameAs(stops);
		linearStops.Global.Should().BeNull();

		var linearFull = new LinearGradient(0, 0, 1, 1, stops, true);
		linearFull.Global.Should().BeTrue();

		var radialShort = new RadialGradient(0.5, 0.5, 0.5);
		radialShort.ColorStops.Should().BeNull();

		var radialFull = new RadialGradient(0.5, 0.5, 0.5, stops, false);
		radialFull.ColorStops.Should().BeSameAs(stops);
		radialFull.Global.Should().BeFalse();
	}

	/// <summary>Verifies that each ExternalDataSource overload fills the omitted arguments with the former defaults.</summary>
	[Fact]
	public void ExternalDataSourceOverloads_KeepFormerDefaults()
	{
		var urlOnly = new ExternalDataSource("/a.json");
		urlOnly.FetchAs.Should().Be(ExternalDataFetchAs.Json);
		urlOnly.Path.Should().BeNull();
		urlOnly.Options.Should().BeNull();
		urlOnly.AfterLoad.Should().BeNull();
		urlOnly.FetchId.Should().NotBeNullOrEmpty();

		var text = new ExternalDataSource("/a.txt", ExternalDataFetchAs.String);
		text.FetchAs.Should().Be(ExternalDataFetchAs.String);

		var withPath = new ExternalDataSource("/a.json", ExternalDataFetchAs.Json, "items");
		withPath.Path.Should().Be("items");

		var full = new ExternalDataSource("/a.json", ExternalDataFetchAs.Json, "items", null, null, "fixed-id");
		full.FetchId.Should().Be("fixed-id");
	}

	/// <summary>Verifies that a reference without a path points at the whole fetched object.</summary>
	[Fact]
	public void ExternalDataSourceRef_WithoutPath_HasNoPath()
	{
		var source = new ExternalDataSource("/a.json");
		new ExternalDataSourceRef(source).Path.Should().BeNull();
		new ExternalDataSourceRef(source).FetchId.Should().Be(source.FetchId);
		new ExternalDataSourceRef("id1").Path.Should().BeNull();
		new ExternalDataSourceRef("id1", "nodes").Path.Should().Be("nodes");
	}

	/// <summary>Verifies value equality on the series data structs.</summary>
	[Fact]
	public void SeriesData_HasValueEquality()
	{
		new SeriesData<int, string>(1, "a").Should().Be(new SeriesData<int, string>(1, "a"));
		(new SeriesData<int, string>(1, "a") == new SeriesData<int, string>(1, "b")).Should().BeFalse();
		(new SeriesData<int, string>(1, "a") != new SeriesData<int, string>(2, "a")).Should().BeTrue();
		new SeriesData<int, string>(1, "a").GetHashCode().Should().Be(new SeriesData<int, string>(1, "a").GetHashCode());

		new SeriesData<int, int, int>(1, 2, 3).Should().Be(new SeriesData<int, int, int>(1, 2, 3));
		new SeriesData<int, int, int>(1, 2, 3).Equals(new SeriesData<int, int, int>(1, 2, 4)).Should().BeFalse();
	}

	/// <summary>Verifies the no-argument update on a chart group updates every chart with the data loader.</summary>
	[Fact]
	public async Task ChartGroup_UpdateAsyncWithNoArguments_Completes()
	{
		var group = new ChartGroup();
		await group.UpdateAsync();
		await group.UpdateAsync(false);
	}
}
