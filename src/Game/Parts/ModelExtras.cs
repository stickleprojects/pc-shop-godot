using System.Collections.Generic;
using Godot;
using PcShop.Core.Parts;

namespace PcShop.Game.Parts;

/// <summary>Reads a node's glTF extras (Godot's "extras" metadata) as plain C# values for PcShop.Core.Parts.ModelData.</summary>
public static class ModelExtras
{
    /// <summary>The name of the node metadata that holds the glTF extras.</summary>
    public const string MetaKey = "extras";

    /// <summary>The extras of <paramref name="node"/>, or an empty dictionary when it has none.</summary>
    public static Dictionary<string, object?> Of(Node node)
    {
        var result = new Dictionary<string, object?>();
        if (!node.HasMeta(MetaKey))
        {
            return result;
        }

        foreach (var pair in node.GetMeta(MetaKey).AsGodotDictionary())
        {
            result[pair.Key.AsString()] = Plain(pair.Value);
        }

        return result;
    }

    /// <summary>Sets the <c>label</c> extra of <paramref name="node"/> (the name the picker shows for it) to <paramref name="label"/>, on a copy of its extras so that no other instance of the model changes.</summary>
    public static void SetLabel(Node node, string label)
    {
        var extras = node.HasMeta(MetaKey) ? node.GetMeta(MetaKey).AsGodotDictionary().Duplicate() : new Godot.Collections.Dictionary();
        extras[ModelData.LabelKey] = label;
        node.SetMeta(MetaKey, extras);
    }

    private static object? Plain(Variant value)
    {
        switch (value.VariantType)
        {
            case Variant.Type.Nil:
                return null;
            case Variant.Type.Bool:
                return value.AsBool();
            case Variant.Type.Int:
                return value.AsInt64();
            case Variant.Type.Float:
                return value.AsDouble();
            case Variant.Type.String:
                return value.AsString();
            case Variant.Type.Array:
                var list = new List<object?>();
                foreach (var item in value.AsGodotArray())
                {
                    list.Add(Plain(item));
                }

                return list;
            default:
                return value.ToString();
        }
    }
}
