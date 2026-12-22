using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;

namespace PcShop.Core.Parts;

/// <summary>
/// Reads parts by id. It does not know where the files are: it is given a function that returns a part's data text, or null when there is no such part
/// (the game reads <c>res://assets/parts/&lt;id&gt;/part.json</c>). Every error starts with the part's id and names the fact.
/// </summary>
public sealed class PartCatalogue
{
    private const string NameKey = "name";
    private const string FitsKey = "fits";
    private const string PriceKey = "price";
    private const string SlotsKey = "slots";
    private const string PowerKey = "power";
    private const string PointKey = "point";
    private const string TakesKey = "takes";
    private const string PiecesKey = "pieces";
    private const string NodeKey = "node";
    private const string RemovableKey = "removable";
    private const string ConnectorsKey = "connectors";
    private const string LabelKey = "label";
    private const string SpareLabelKey = "spareLabel";
    private const string IdKey = "id";
    private const string KindKey = "kind";
    private const string RoleKey = "role";
    private const string RailsKey = "rails";
    private const string SourceRole = "source";
    private const string SinkRole = "sink";
    private const string ScrewsKey = "screws";
    private const string InTheWayKey = "inTheWay";

    private readonly Func<string, string?> _read;
    private readonly Func<string, GlbBounds?>? _models;

    /// <summary>A catalogue that reads a part's data text through <paramref name="read"/>.</summary>
    /// <param name="read">Returns the text of the part with the id it is given, or null when there is no such part.</param>
    /// <param name="models">Gives the model's bounds of the part with an id, or null when it has none; when it is given, a piece's node must be one of its parent's model. Left out, that is not checked.</param>
    public PartCatalogue(Func<string, string?> read, Func<string, GlbBounds?>? models = null)
    {
        ArgumentNullException.ThrowIfNull(read);
        _read = read;
        _models = models;
    }

    /// <summary>The part with the id <paramref name="id"/>, or the first error found, which starts with the id.</summary>
    public ModelDataResult<Part> Find(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (PartId.Problem(id) is { } problem)
        {
            return ModelDataResult<Part>.Fail(problem);
        }

        var text = _read(id);
        if (text is null)
        {
            return ModelDataResult<Part>.Fail($"{id}: there is no such part (no part.json for it)");
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            var json = ShopJson.Root(document.RootElement);
            var name = json.Text(NameKey);
            var kind = PartId.KindOf(id);
            var fits = kind == CaseModel.KindId && !json.Has(FitsKey) ? null : json.Text(FitsKey);
            int? price = json.Has(PriceKey) ? json.PositiveWholeNumber(PriceKey) : null;
            var (facts, words) = PartKinds.ReadFacts(kind, json);
            var slots = json.Has(SlotsKey) ? ReadSlots(json, SlotsKey, []) : [];
            var pieces = json.Has(PiecesKey) ? ReadPieces(json, id, slots) : [];
            var power = json.Has(PowerKey) ? PartPower.Read(json.Object(PowerKey)) : null;
            var connectors = json.Has(ConnectorsKey) ? ReadConnectors(json) : [];
            var screws = json.Has(ScrewsKey) ? json.PositiveWholeNumber(ScrewsKey) : 0;
            var inTheWay = json.Has(InTheWayKey) ? json.TextsMayBeEmpty(InTheWayKey) : null;
            json.End();
            return ModelDataResult<Part>.Ok(new Part(id, name, fits, facts, [.. slots, .. pieces.SelectMany(piece => piece.Slots)], price, words, power, pieces.Count > 0 ? pieces : null, screws, inTheWay, connectors.Count > 0 ? connectors : null));
        }
        catch (ShopDataException e)
        {
            return ModelDataResult<Part>.Fail($"{id}: {e.Message}");
        }
        catch (JsonException e)
        {
            return ModelDataResult<Part>.Fail($"{id}: the part's data is not valid JSON: {e.Message}");
        }
    }

    // The connectors in the list at 'connectors': each an id (used once), the kind of plug it takes, the point named in the model where the plug goes, whether it feeds its cable
    // (role 'source'; 'sink', the default, takes what the cable carries) and the power rails it carries into the part, if any.
    private static List<ConnectorSpec> ReadConnectors(ShopJson json)
    {
        var connectors = new List<ConnectorSpec>();
        foreach (var entry in json.Objects(ConnectorsKey))
        {
            var connectorId = entry.Text(IdKey);
            if (connectors.Any(connector => connector.Id == connectorId))
            {
                throw new ShopDataException($"'{entry.Where(IdKey)}' names '{connectorId}' twice");
            }

            var point = entry.Text(PointKey);
            if (!point.StartsWith(ConnectorSpec.PointPrefix, StringComparison.Ordinal))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' is not a connector: a connector's point starts with '{ConnectorSpec.PointPrefix}'");
            }

            if (connectors.Any(connector => connector.Point == point))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' names '{point}' twice");
            }

            var role = entry.Has(RoleKey) ? entry.Text(RoleKey) : SinkRole;
            if (role is not (SourceRole or SinkRole))
            {
                throw new ShopDataException($"'{entry.Where(RoleKey)}' must be '{SourceRole}' or '{SinkRole}'");
            }

            var rails = entry.Has(RailsKey) ? entry.Texts(RailsKey) : [];
            if (rails.FirstOrDefault(rail => !PartPower.Rails.Contains(rail)) is { } unknown)
            {
                throw new ShopDataException($"'{entry.Where(RailsKey)}' names '{unknown}', which is not a rail the game knows: use {string.Join(", ", PartPower.Rails)}");
            }

            var spare = entry.Has(SpareLabelKey) ? entry.Text(SpareLabelKey) : null;
            connectors.Add(new ConnectorSpec(connectorId, entry.Text(KindKey), point, role == SourceRole, rails, entry.Text(LabelKey), spare));
            entry.End();
        }

        return connectors;
    }

    // The part's pieces, each a labelled node of its own model with its own name and, if it holds any part, its slots (a socket does; a chip or a connector drawn as a piece of its own, so that its box is its own, has none). A piece is not removable yet: the key is there so that it can be one later.
    private List<PartPiece> ReadPieces(ShopJson json, string id, List<PartSlot> own)
    {
        var pieces = new List<PartPiece>();
        var known = new List<PartSlot>(own);
        foreach (var entry in json.Objects(PiecesKey))
        {
            var node = entry.Text(NodeKey);
            var name = entry.Text(NameKey);
            if (pieces.Any(piece => piece.Node == node))
            {
                throw new ShopDataException($"'{entry.Where(NodeKey)}' names '{node}' twice");
            }

            if (entry.Flag(RemovableKey))
            {
                throw new ShopDataException($"'{entry.Where(RemovableKey)}' is true, which is not supported yet: a piece is not removable, so it must be false");
            }

            if (_models?.Invoke(id) is { } model && !model.HasNode(node))
            {
                throw new ShopDataException($"'{entry.Where(NodeKey)}' is '{node}', which is not a node of the part's model");
            }

            var slots = entry.Has(SlotsKey) ? ReadSlots(entry, SlotsKey, known) : [];
            known.AddRange(slots);
            entry.End();
            pieces.Add(new PartPiece(node, name, slots));
        }

        return pieces;
    }

    // The slots in the list at <key>, each a named point and the kind of part it takes; a point is named once, in no other list of the part, and starts with the slot prefix.
    private static List<PartSlot> ReadSlots(ShopJson json, string key, List<PartSlot> elsewhere)
    {
        var slots = new List<PartSlot>();
        foreach (var entry in json.Objects(key))
        {
            var point = entry.Text(PointKey);
            if (!point.StartsWith(SlotPoints.Prefix, StringComparison.Ordinal))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' is not a slot: a slot's name starts with '{SlotPoints.Prefix}'");
            }

            if (slots.Any(slot => slot.Point == point))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' names '{point}' twice");
            }

            if (elsewhere.Any(slot => slot.Point == point))
            {
                throw new ShopDataException($"'{entry.Where(PointKey)}' names '{point}', which '{SlotsKey}' or another piece has too: a slot is in one list only");
            }

            slots.Add(new PartSlot(point, entry.Text(TakesKey)));
            entry.End();
        }

        return slots;
    }
}
