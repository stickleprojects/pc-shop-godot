using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace PcShop.Tests;

/// <summary>Reading what is inside a model file, for the tests that check the models' own data.</summary>
internal static class ModelFiles
{
    // A .glb is a header, then a JSON chunk that has its own header (length, then type) before the JSON.
    private const int GlbHeaderBytes = 12;
    private const int ChunkHeaderBytes = 8;

    /// <summary>The JSON of the .glb at <paramref name="path"/>: its nodes, images and the rest of the scene description.</summary>
    /// <param name="path">A <c>res://</c> path of a .glb.</param>
    /// <returns>The parsed JSON; the caller disposes it.</returns>
    public static JsonDocument ReadJson(string path)
    {
        var bytes = File.ReadAllBytes(ProjectSettings.GlobalizePath(path));
        var length = (int)BitConverter.ToUInt32(bytes, GlbHeaderBytes);
        return JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, GlbHeaderBytes + ChunkHeaderBytes, length));
    }
}
