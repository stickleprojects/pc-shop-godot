using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace PcShop.Core;

/// <summary>The camera limits of the closed case (the <c>view.closed</c> extra), in degrees and metres.</summary>
/// <param name="ElevationMin">Lowest eye elevation above the bench, in degrees.</param>
/// <param name="ElevationMax">Highest eye elevation, in degrees.</param>
/// <param name="ElevationStart">Elevation the game starts at, in degrees.</param>
/// <param name="ZoomOut">Furthest eye distance from the case, in metres (the whole bench in view).</param>
/// <param name="ZoomIn">Closest eye distance, in metres (a close look at a part).</param>
public sealed record ViewLimits(
    double ElevationMin,
    double ElevationMax,
    double ElevationStart,
    double ZoomOut,
    double ZoomIn);

/// <summary>What reading a piece of model data gave: a value, or a clear error that names the key.</summary>
public sealed class ModelDataResult<T>
{
    private readonly T? _value;

    private ModelDataResult(T? value, string? error)
    {
        _value = value;
        Error = error;
    }

    /// <summary>True when the data was read and is valid.</summary>
    public bool IsValid => Error is null;

    /// <summary>Why the data was refused; null when it is valid.</summary>
    public string? Error { get; }

    /// <summary>The value; throws when the data was refused.</summary>
    public T Value => IsValid
        ? _value!
        : throw new InvalidOperationException(Error);

    internal static ModelDataResult<T> Ok(T value) => new(value, null);

    internal static ModelDataResult<T> Fail(string error) => new(default, error);
}

/// <summary>
/// Reads and validates the data the models carry (docs/model-data.md): the extras Blender's custom
/// properties become in the glTF files. The game layer hands in plain C# values, a node's extras
/// as a dictionary, so this stays free of Godot and testable on its own.
/// </summary>
public static class ModelData
{
    // view.closed holds its numbers in this order: elevation minimum, maximum, start, zoom-out, zoom-in (the first two are read by position, as 0 and 1).
    private const int ViewNumberCount = 5;
    private const int StartIndex = 2;
    private const int ZoomOutIndex = 3;
    private const int ZoomInIndex = 4;

    // An eye elevation runs from level with the bench to straight above it: this is the straight-above end, in degrees.
    private const double HorizontalToStraightUpDegrees = 90;

    /// <summary>Extras key: the camera limits for the closed case.</summary>
    public const string ViewClosedKey = "view.closed";

    /// <summary>Extras key: the name shown while the part is hovered.</summary>
    public const string LabelKey = "label";

    /// <summary>Extras key: how far the cover slides off its rails, in metres.</summary>
    public const string CoverTravelKey = "cover.travel";

    /// <summary>Reads <c>view.closed</c>: five numbers, eye minimum, maximum and start (degrees), zoom-out and zoom-in (metres).</summary>
    public static ModelDataResult<ViewLimits> ParseView(IReadOnlyDictionary<string, object?> extras)
    {
        ArgumentNullException.ThrowIfNull(extras);
        if (!extras.TryGetValue(ViewClosedKey, out var raw) || raw is null)
        {
            return ModelDataResult<ViewLimits>.Fail($"missing '{ViewClosedKey}'");
        }

        if (raw is string || raw is not IEnumerable items)
        {
            return ModelDataResult<ViewLimits>.Fail($"'{ViewClosedKey}' must be a list of 5 numbers");
        }

        var numbers = new List<double>();
        foreach (var item in items)
        {
            if (!TryNumber(item, out var n))
            {
                return ModelDataResult<ViewLimits>.Fail($"'{ViewClosedKey}' holds a value that is not a finite number");
            }

            numbers.Add(n);
        }

        if (numbers.Count != ViewNumberCount)
        {
            return ModelDataResult<ViewLimits>.Fail(
                $"'{ViewClosedKey}' must hold 5 numbers, not {numbers.Count}");
        }

        var view = new ViewLimits(numbers[0], numbers[1], numbers[StartIndex], numbers[ZoomOutIndex], numbers[ZoomInIndex]);
        if (view.ElevationMin < 0 || view.ElevationMax > HorizontalToStraightUpDegrees || view.ElevationMin > view.ElevationMax)
        {
            return ModelDataResult<ViewLimits>.Fail(
                $"'{ViewClosedKey}' elevation range must satisfy 0 <= minimum <= maximum <= 90 degrees");
        }

        if (view.ElevationStart < view.ElevationMin || view.ElevationStart > view.ElevationMax)
        {
            return ModelDataResult<ViewLimits>.Fail(
                $"'{ViewClosedKey}' start elevation must lie between the minimum and the maximum");
        }

        if (view.ZoomIn <= 0 || view.ZoomIn >= view.ZoomOut)
        {
            return ModelDataResult<ViewLimits>.Fail(
                $"'{ViewClosedKey}' zoom distances must satisfy 0 < zoom-in < zoom-out");
        }

        return ModelDataResult<ViewLimits>.Ok(view);
    }

    /// <summary>Reads <c>label</c>: a non-empty text, trimmed.</summary>
    public static ModelDataResult<string> ParseLabel(IReadOnlyDictionary<string, object?> extras)
    {
        ArgumentNullException.ThrowIfNull(extras);
        if (!extras.TryGetValue(LabelKey, out var raw) || raw is null)
        {
            return ModelDataResult<string>.Fail($"missing '{LabelKey}'");
        }

        if (raw is not string text || string.IsNullOrWhiteSpace(text))
        {
            return ModelDataResult<string>.Fail($"'{LabelKey}' must be a non-empty text");
        }

        return ModelDataResult<string>.Ok(text.Trim());
    }

    /// <summary>Reads <c>cover.travel</c>: a positive, finite distance in metres.</summary>
    public static ModelDataResult<double> ParseCoverTravel(IReadOnlyDictionary<string, object?> extras)
    {
        ArgumentNullException.ThrowIfNull(extras);
        if (!extras.TryGetValue(CoverTravelKey, out var raw) || raw is null)
        {
            return ModelDataResult<double>.Fail($"missing '{CoverTravelKey}'");
        }

        if (!TryNumber(raw, out var travel) || travel <= 0)
        {
            return ModelDataResult<double>.Fail($"'{CoverTravelKey}' must be a positive number of metres");
        }

        return ModelDataResult<double>.Ok(travel);
    }

    private static bool TryNumber(object? value, out double number)
    {
        number = 0;
        if (value is null or bool or string or char)
        {
            return false;
        }

        if (value is not IConvertible convertible)
        {
            return false;
        }

        try
        {
            number = convertible.ToDouble(CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is InvalidCastException or FormatException or OverflowException)
        {
            return false;
        }

        return double.IsFinite(number);
    }
}
