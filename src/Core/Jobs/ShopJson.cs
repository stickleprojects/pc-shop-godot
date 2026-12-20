using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace PcShop.Core.Jobs;

/// <summary>A refusal found while reading the shop data; its message names the key. <see cref="ShopData.Parse"/> turns it into a result.</summary>
internal sealed class ShopDataException(string message) : Exception(message);

/// <summary>
/// A strict reader of one JSON object: every key is read by name with its type checked, a missing key is an error, and
/// <see cref="End"/> turns any key nobody read into an error. Errors name the key by its path, such as <c>post.lines</c>.
/// </summary>
internal sealed class ShopJson
{
    private readonly JsonElement _object;
    private readonly string _path;
    private readonly HashSet<string> _read = [];

    private ShopJson(JsonElement element, string path)
    {
        _object = element;
        _path = path;
    }

    /// <summary>Reads the document's root, which must be an object.</summary>
    public static ShopJson Root(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new ShopDataException("the data must be one JSON object");
        }

        return new ShopJson(element, string.Empty);
    }

    /// <summary>The JSON object itself, for a part of the file that <see cref="System.Text.Json"/> reads into a config record.</summary>
    public JsonElement Element => _object;

    public string Text(string key)
    {
        var element = Find(key, JsonValueKind.String, "a text");
        var text = element.GetString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ShopDataException($"'{PathOf(key)}' must not be empty");
        }

        return text;
    }

    /// <summary>A true or false.</summary>
    public bool Flag(string key)
    {
        _read.Add(key);
        if (!_object.TryGetProperty(key, out var element))
        {
            throw new ShopDataException($"missing '{PathOf(key)}'");
        }

        return element.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? element.GetBoolean()
            : throw new ShopDataException($"'{PathOf(key)}' must be true or false");
    }

    public int WholeNumber(string key)
    {
        var element = Find(key, JsonValueKind.Number, "a whole number");
        if (!element.TryGetInt32(out var value))
        {
            throw new ShopDataException($"'{PathOf(key)}' must be a whole number");
        }

        return value;
    }

    public int PositiveWholeNumber(string key)
    {
        var value = WholeNumber(key);
        return value > 0 ? value : throw new ShopDataException($"'{PathOf(key)}' must be more than 0");
    }

    public int NonNegativeWholeNumber(string key)
    {
        var value = WholeNumber(key);
        return value >= 0 ? value : throw new ShopDataException($"'{PathOf(key)}' must not be negative");
    }

    public double PositiveNumber(string key)
    {
        var element = Find(key, JsonValueKind.Number, "a number");
        var value = element.GetDouble();
        return double.IsFinite(value) && value > 0
            ? value
            : throw new ShopDataException($"'{PathOf(key)}' must be a number more than 0");
    }

    /// <summary>A finite number, positive, zero or negative (a place along an axis, measured from a point).</summary>
    public double Number(string key)
    {
        var value = Find(key, JsonValueKind.Number, "a number").GetDouble();
        return double.IsFinite(value) ? value : throw new ShopDataException($"'{PathOf(key)}' must be a finite number");
    }

    public double NonNegativeNumber(string key)
    {
        var element = Find(key, JsonValueKind.Number, "a number");
        var value = element.GetDouble();
        return double.IsFinite(value) && value >= 0
            ? value
            : throw new ShopDataException($"'{PathOf(key)}' must be a number, 0 or more");
    }

    /// <summary>The names of this object's keys, in the file's order; the caller reads each as an object with <see cref="Object"/>.</summary>
    public IReadOnlyList<string> Keys => [.. _object.EnumerateObject().Select(property => property.Name)];

    public IReadOnlyList<string> Texts(string key)
    {
        var items = TextsMayBeEmpty(key);
        return items.Count > 0 ? items : throw new ShopDataException($"'{PathOf(key)}' must hold at least one text");
    }

    /// <summary>A list of texts that may hold none, such as the faults of a card that works.</summary>
    public IReadOnlyList<string> TextsMayBeEmpty(string key)
    {
        var element = Find(key, JsonValueKind.Array, "a list of texts");
        var items = new List<string>();
        var index = 0;
        foreach (var item in element.EnumerateArray())
        {
            var text = item.ValueKind == JsonValueKind.String ? item.GetString() : null;
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ShopDataException($"'{PathOf(key)}[{index.ToString(CultureInfo.InvariantCulture)}]' must be a non-empty text");
            }

            items.Add(text);
            index++;
        }

        return items;
    }

    /// <summary>The entries of a list that must hold at least one object, each read like any other object and named by its place, such as <c>criteria[1]</c>.</summary>
    public IReadOnlyList<ShopJson> Objects(string key)
    {
        var element = Find(key, JsonValueKind.Array, "a list of objects");
        var items = new List<ShopJson>();
        foreach (var item in element.EnumerateArray())
        {
            var path = $"{PathOf(key)}[{items.Count.ToString(CultureInfo.InvariantCulture)}]";
            items.Add(item.ValueKind == JsonValueKind.Object ? new ShopJson(item, path) : throw new ShopDataException($"'{path}' must be an object"));
        }

        return items.Count > 0 ? items : throw new ShopDataException($"'{PathOf(key)}' must hold at least one entry");
    }

    /// <summary>True when the object has the key, whatever its value; the key counts as read, so <see cref="End"/> does not report it.</summary>
    public bool Has(string key)
    {
        _read.Add(key);
        return _object.TryGetProperty(key, out _);
    }

    /// <summary>A key's place in the data, such as <c>criteria[1].check</c>, for an error that names it.</summary>
    public string Where(string key) => PathOf(key);

    public ShopJson Object(string key) => new(Find(key, JsonValueKind.Object, "an object"), PathOf(key));

    /// <summary>Fails on any key of this object that no reader asked for.</summary>
    public void End()
    {
        foreach (var property in _object.EnumerateObject())
        {
            if (!_read.Contains(property.Name))
            {
                throw new ShopDataException($"unknown key '{PathOf(property.Name)}'");
            }
        }
    }

    private string PathOf(string key) => _path.Length == 0 ? key : $"{_path}.{key}";

    private JsonElement Find(string key, JsonValueKind kind, string described)
    {
        _read.Add(key);
        if (!_object.TryGetProperty(key, out var element))
        {
            throw new ShopDataException($"missing '{PathOf(key)}'");
        }

        return element.ValueKind == kind
            ? element
            : throw new ShopDataException($"'{PathOf(key)}' must be {described}");
    }
}
