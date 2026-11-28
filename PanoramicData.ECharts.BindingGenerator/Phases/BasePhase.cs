using System.Data;
using System.Text.Json;
using PanoramicData.ECharts.BindingGenerator.Types;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace PanoramicData.ECharts.BindingGenerator.Phases;

internal abstract class BasePhase
{
	protected readonly TypeCollection typeCollection;

	private readonly Dictionary<string, Func<ObjectType, OptionProperty, JsonProperty, IPropertyType?>> singleTypeMappers;

	protected BasePhase(TypeCollection typeCollection)
	{
		this.typeCollection = typeCollection;
		singleTypeMappers = new()
		{
			["object"] = (_, optProp, prop) => ParseObjectType(optProp, prop.Name, prop.Value, dataPrefix: prop.Name, typeGroup: "Options"),
			["enum"] = MapUnmappedEnum,
			["string"] = (_, _, _) => new SimpleType("string"),
			["number"] = (_, _, prop) => MapNumber(prop),
			["boolean"] = (_, _, _) => new SimpleType("bool"),
			["color"] = (_, _, _) => new MappedCustomType(typeof(Color)),
			["function"] = (_, _, _) => new MappedCustomType(typeof(Function)),
			["array"] = TypeCollection.MapArrayType,
			["*"] = (_, _, _) => new SimpleType("object"),
		};
	}

	internal abstract void Run(JsonElement root);

	protected virtual IPropertyType? ParseObjectType(OptionProperty parent, string propName, JsonElement value, string dataPrefix, string typeGroup)
	{
		// special handling for 'anyOf' arrays
		if (value.TryGetProperty("anyOf", out var anyOfElement))
		{
			ParseAnyOfTypes(parent, propName, anyOfElement);
			return new SimpleType("object");
		}

		// special handling for "data" elements
		if (propName == "data")
		{
			propName = dataPrefix + "Data";
		}

		// special case
		if (propName == "<style_name>")
		{
			propName = "RichStyleName";
		}

		// create a new type --> we parse the type completely, so we can do a (deep) duplicate check
		var objType = new ObjectType(parent, propName, typeGroup);

		if (value.TryGetProperty("properties", out var childProps))
		{
			foreach (JsonProperty childProp in childProps.EnumerateObject())
			{
				objType.Properties.Add(ParseProperty(objType, childProp));
			}
		}

		typeCollection.TrackType(objType);

		// there are a lot of types that are 90% similar
		// we could generate a unique type for each, but in some cases that would result in 300 very silimar types
		// so merging seems to be the best option
		return typeCollection.MergeType(objType);
	}

	private void ParseAnyOfTypes(OptionProperty parent, string propName, JsonElement anyOfElement)
	{
		// generate child types
		foreach (JsonElement anyOfItemElement in anyOfElement.EnumerateArray())
		{
			var anyOfType = GetAnyOfType(anyOfItemElement, propName);

			// special case
			if (anyOfType.Contains("xxx", StringComparison.Ordinal))
			{
				continue;
			}

			_ = ParseObjectType(parent, anyOfType, anyOfItemElement, dataPrefix: anyOfType, typeGroup: propName);
		}
	}

	protected virtual OptionProperty ParseProperty(ObjectType parentType, JsonProperty prop)
	{
		// special case
		var propName = prop.Name == "<style_name>" ? "RichStyleName" : prop.Name;

		var optProp = new OptionProperty(parentType, propName, Helper.ToClassName(propName));

		ParseBasicInfo(optProp, prop.Value);

		// always parse uiControl after type+default, since we might override certain values
		if (prop.Value.TryGetProperty("uiControl", out var uiControlProp))
		{
			ApplyUiControl(optProp, uiControlProp);
		}

		if (prop.Value.TryGetProperty("items", out var itemsProp))
		{
			// items requires special handling
			// we need to define an item type, e.g. MediaItem and pass this to the MapType function
			// MapType can then generate List<MediaItem> instead of List<object>

			var itemName = parentType.Name + Helper.ToClassName(propName);
			optProp.ItemType = ParseObjectType(optProp, itemName, itemsProp, dataPrefix: itemName, typeGroup: parentType.TypeGroup ?? "Options");
		}

		// at this point we can decide how to map the type
		optProp.MappedType = MapType(parentType, optProp, prop);

		return optProp;
	}

	private void ParseBasicInfo(OptionProperty optProp, JsonElement value)
	{
		if (value.TryGetProperty("description", out var descProp))
		{
			optProp.Description = descProp.GetString();
		}

		if (value.TryGetProperty("type", out var typeProp))
		{
			optProp.AddTypes(Helper.ParsePropertyTypes(typeProp));
		}

		if (value.TryGetProperty("default", out var defaultProp))
		{
			optProp.Default = ParseDefault(defaultProp);
		}
	}

	private static void ApplyUiControl(OptionProperty optProp, JsonElement uiControlProp)
	{
		if (uiControlProp.TryGetProperty("type", out var subTypeProp))
		{
			ApplyUiControlType(optProp, uiControlProp, subTypeProp.GetString()?.ToLowerInvariant());
		}

		if (uiControlProp.TryGetProperty("default", out var subDefaultProp))
		{
			optProp.Default = subDefaultProp.GetString();
		}
	}

	private static void ApplyUiControlType(OptionProperty optProp, JsonElement uiControlProp, string? subType)
	{
		if (subType == "enum")
		{
			// An enum uiControl carries a default, a comma-separated options list and a type,
			// e.g. default 'butt' with options 'butt,round,square'. Replace 'string' with 'enum'.
			optProp.RemoveType("string");
			optProp.AddType("enum");

			if (uiControlProp.TryGetProperty("options", out var subOptionsProp))
			{
				optProp.EnumOptions = (subOptionsProp.GetString() ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			}
		}
		else if (subType == "color")
		{
			// A color uiControl carries a default such as '#fff' and a type of 'color'.
			// Replace the 'string' and 'object' types with 'color'.
			optProp.RemoveType("string");
			optProp.RemoveType("object");
			optProp.AddType("color");
		}
		else if (!string.IsNullOrWhiteSpace(subType) && subType is not ("text" or "percent" or "angle"))
		{
			optProp.AddType(subType);
		}
	}

	protected virtual object? ParseDefault(JsonElement element) => element.ValueKind switch
	{
		JsonValueKind.String => ParseDefaultAsString(element),
		JsonValueKind.False => false,
		JsonValueKind.True => true,
		JsonValueKind.Number => element.GetDouble(),
		_ => null
	};

	protected virtual string ParseDefaultAsString(JsonElement element)
	{
		var str = element.GetString()!.Trim('\'', '"'); // trim single quotes

		// special handling for arrays
		if (str.StartsWith('['))
		{
			str = str.Replace("\"", "").Replace("'", "");
		}

		return str;
	}

	private readonly record struct Mapping(IPropertyType? Type);

	private static readonly Dictionary<(string, string), Func<string, IPropertyType>> typePairMappers = new()
	{
		[("boolean", "number")] = _ => new MappedCustomType(typeof(NumberOrBool)),
		[("number", "string")] = _ => new MappedCustomType(typeof(NumberOrString)),
		[("icon", "string")] = name => new MappedEnumType(name, typeof(Icon)),
		[("array", "string")] = name => new MappedEnumType(name, typeof(Icon)),
		[("array", "number")] = _ => new MappedCustomType(typeof(NumberOrNumberArray)),
		[("function", "string")] = _ => new MappedCustomType(typeof(StringOrFunction)),
		[("function", "number")] = _ => new MappedCustomType(typeof(NumberOrFunction)),
		[("function", "object")] = _ => new MappedCustomType(typeof(ObjectOrFunction)),
		[("array", "percentvector")] = _ => new SimpleType("double[]"),
		[("array", "vector")] = _ => new SimpleType("double[]"),
		[("array", "color")] = _ => new MappedCustomType(typeof(ColorArray)),
		[("color", "function")] = _ => new MappedCustomType(typeof(ColorOrFunction)),
		[("color", "number")] = _ => new SimpleType("double"),
	};

	private static readonly Dictionary<string, Type> typeTripleMappings = new()
	{
		["function,number,string"] = typeof(NumberOrStringOrFunction),
		["function,icon,string"] = typeof(StringOrFunction),
		["date,number,string"] = typeof(NumberOrString),
		["array,function,number"] = typeof(NumberArrayOrFunction),
		["array,number,vector"] = typeof(NumberArray),
	};

	protected virtual IPropertyType? MapType(ObjectType parent, OptionProperty optProp, JsonProperty prop)
	{
		// sanity checks
		if (optProp.Types == null || optProp.Types.Count == 0)
		{
			throw new ArgumentException($"JSON property '{prop.Name}' could not be mapped: no type info available");
		}

		// first try mapping enum types by name
		if (typeCollection.TryGetMappedEnumType(prop.Name, parent.Name, out var mappedEnumType))
		{
			return mappedEnumType;
		}

		var known = MapKnownTypes(parent, optProp, prop);
		return known is null ? MapUnknownType(parent, optProp, prop) : known.Value.Type;
	}

	private Mapping? MapKnownTypes(ObjectType parent, OptionProperty optProp, JsonProperty prop)
	{
		var types = optProp.Types;
		return types.Count switch
		{
			1 => singleTypeMappers.TryGetValue(types[0], out var mapper) ? new Mapping(mapper(parent, optProp, prop)) : null,
			2 => typePairMappers.TryGetValue((types[0], types[1]), out var pairMapper) ? new Mapping(pairMapper(prop.Name)) : null,
			3 => typeTripleMappings.TryGetValue(string.Join(',', types), out var tripleType) ? new Mapping(new MappedCustomType(tripleType)) : null,
			_ => null
		};
	}

	// we don't want to use double for indices
	private static SimpleType MapNumber(JsonProperty prop)
		=> prop.Name.Contains("index", StringComparison.InvariantCultureIgnoreCase) ? new SimpleType("int") : new SimpleType("double");

	private static SimpleType MapUnmappedEnum(ObjectType parent, OptionProperty optProp, JsonProperty prop)
	{
		// don't care that fontFamily/cursor isn't mapped, warn about all other unmapped types
		if (prop.Name is "fontFamily" or "cursor")
		{
			return new SimpleType("string");
		}

		var enumValues = string.Join(',', optProp.EnumOptions ?? []);
		Console.WriteLine($"WARNING: enum type '{prop.Name}' in '{parent.Name}' with values '{enumValues}' is not mapped");
		return new SimpleType("string")
		{
			TypeWarning = $"enum type '{prop.Name}' in '{parent.Name}' with values '{enumValues}' is not mapped"
		};
	}

	private static SimpleType MapUnknownType(ObjectType parent, OptionProperty optProp, JsonProperty prop)
	{
		// give additional enum warning if any of the types is an enum
		var typeList = string.Join(',', optProp.Types);
		if (optProp.Types.Contains("enum"))
		{
			Console.WriteLine($"WARNING: {typeList} type '{prop.Name}' in '{parent.Name}' with values '{string.Join(',', optProp.EnumOptions ?? [])}' is not mapped");
		}

		Console.WriteLine($"ERROR: Failed to map property '{prop.Name}' in type '{parent.Name}' with types '{typeList}'");

		return new SimpleType("object")
		{
			TypeWarning = $"Failed to map property '{prop.Name}' in type '{parent.Name}' with types '{typeList}'"
		};
	}

	protected bool CompareType(ObjectType lookupType, ObjectType objType)
	{
		var propNamesA = GetPropertyList(lookupType);
		var propNamesB = GetPropertyList(objType);

		if (propNamesA != propNamesB)
		{
			Console.WriteLine($"!!! Type compare error: {lookupType.Name}");
			Console.WriteLine($"\tA: {propNamesA}");
			Console.WriteLine($"\tB: {propNamesB}");

			//TODO return false;
		}

		return true;
	}

	protected string GetPropertyList(ObjectType objectType)
	{
		var names = objectType.Properties.Select(p => p.Name).ToList();
		names.Sort();
		return string.Join(",", names);
	}

	protected virtual string GetAnyOfType(JsonElement anyOfItemElement, string postfix)
	{
		if (!anyOfItemElement.TryGetProperty("properties", out var propertiesItem))
		{
			throw new ArgumentException($"Could not determine properties element of {postfix} item");
		}

		if (!propertiesItem.TryGetProperty("type", out var typeElem))
		{
			throw new ArgumentException($"Could not determine type of {postfix} item");
		}

		if (!typeElem.TryGetProperty("default", out var defaultElem))
		{
			throw new ArgumentException($"Could not determine default type value of {postfix} item");
		}

		// for example: in a transform parent the 'type' property defaults to 'filter', which must resolve to TransformFilter

		var cls = Helper.ToClassName(defaultElem.GetString()!.Trim('\''));

		return cls + postfix;
	}
}
