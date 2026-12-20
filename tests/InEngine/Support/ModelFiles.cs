using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace PcShop.Tests.Support;

/// <summary>Reading what is inside a model file, for the tests that check the models' own data.</summary>
public static class ModelFiles
{
    // A .glb is a header, then a JSON chunk that has its own header (length, then type) before the JSON.
    /// <summary>The bytes of a .glb's own header (magic, version, length), before its first chunk.</summary>
    internal const int GlbHeaderBytes = 12;
    /// <summary>The bytes of a chunk's header (its length, then its type), before the chunk's data.</summary>
    internal const int ChunkHeaderBytes = 8;

    /// <summary>The bytes of the file at <paramref name="path"/>, a <c>res://</c> path: a game file is in a mounted pack, with no path on disk.</summary>
    /// <param name="path">The file's <c>res://</c> path.</param>
    /// <returns>The file's bytes.</returns>
    /// <exception cref="FileNotFoundException">There is no such file.</exception>
    public static byte[] ReadBytes(string path) =>
        Godot.FileAccess.FileExists(path) ? Godot.FileAccess.GetFileAsBytes(path) : throw new FileNotFoundException($"there is no {path}", path);

    /// <summary>The JSON of the .glb at <paramref name="path"/>: its nodes, images and the rest of the scene description.</summary>
    /// <param name="path">A <c>res://</c> path of a .glb.</param>
    /// <returns>The parsed JSON; the caller disposes it.</returns>
    public static JsonDocument ReadJson(string path)
    {
        var bytes = ReadBytes(path);
        var length = (int)BitConverter.ToUInt32(bytes, GlbHeaderBytes);
        return JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, GlbHeaderBytes + ChunkHeaderBytes, length));
    }
}
