using PanoramicData.ECharts.BindingGenerator.Types;

namespace PanoramicData.ECharts.BindingGenerator.Generators;

internal class ObjectTypeClassGenerator
{
	private readonly ObjectType objectType;

	private readonly string optionsFile;

	public ObjectTypeClassGenerator(string outputDir, ObjectType objectType)
	{
		this.objectType = objectType;

		string dir = outputDir;
		if (objectType.TypeGroup.Contains("Series", StringComparison.Ordinal))
		{
			var idx = objectType.Name.IndexOf("Series", StringComparison.Ordinal);
			if (idx > 0)
			{
				var seriesName = objectType.Name[0..idx];
				dir = Path.Combine(outputDir, "Series", seriesName);
			}
		}
		else if (objectType.TypeGroup != "Options")
		{
			dir = Path.Combine(outputDir, "Options", objectType.TypeGroup);
		}
		else
		{
			dir = Path.Combine(outputDir, "Options");
		}

		if (dir != outputDir && !Directory.Exists(dir))
		{
			Directory.CreateDirectory(dir);
		}

		optionsFile = Path.Combine(dir, objectType.DotNetType + ".cs");
	}

	public string OptionsFile => optionsFile;

	public void Generate()
	{
		using var writer = new CSharpCodeWriter(optionsFile);
		writer.WriteNotice();
		writer.EmptyLine();

		writer.WriteUsing("System.ComponentModel");
		writer.WriteUsing("System.Text.Json.Serialization");
		writer.EmptyLine();

		writer.WriteNamespace("PanoramicData.ECharts");
		writer.EmptyLine();

		writer.WriteClassDeclaration(objectType.DotNetType);
		writer.OpenBrace();

		foreach (var prop in objectType.Properties)
		{
			if (prop.MappedType == null)
			{
				writer.WriteLine($"//TODO: {prop.PropertyName}");
			}
			else
			{
				// the 'type' property of anyOf objects is mandatory
				string defaultAssign = string.Empty;
				if (objectType.TypeGroup != "Options" && prop.Name == "type")
				{
					defaultAssign = GetDefaultAssign(prop.Default);
				}

				writer.WriteDocumentation(prop.Description);
				writer.WriteLine($"[JsonPropertyName(\"{prop.Name}\")]");
				writer.WriteDefaultValueAttribute(prop.Default);

				if (prop.MappedType.TypeWarning != null)
				{
					writer.WriteLine($"//TODO: Type Warning: {prop.MappedType.TypeWarning}");
				}

				writer.WriteLine($"public {prop.MappedType.DotNetType}? {prop.PropertyName} {{ get; set; }} {defaultAssign}");
				writer.EmptyLine();
			}
		}

		writer.CloseBrace();
	}

	private string GetDefaultAssign(object? defaultValue)
	{
		if (defaultValue == null)
		{
			return string.Empty;
		}

		if (defaultValue is string str)
		{
			return $" = \"{str}\";";
		}
		else if (defaultValue is bool b)
		{
			return $" = {b.ToString().ToLowerInvariant()};";
		}
		else if (defaultValue is double d)
		{
			// Exact comparison is intended: this asks whether d has any fractional part at all.
			// A tolerance would misclassify small-but-real fractions such as 0.0001 as integers.
			if ((d - (int)d) != 0) // NOSONAR S1244
			{
				// doubles with fractional part --> always write .
				return $" = {d.ToString(System.Globalization.CultureInfo.InvariantCulture)};";
			}
			else
			{
				// integers
				return $" = {d};";
			}
		}
		else
		{
			return $" = {defaultValue};";
		}
	}
}
