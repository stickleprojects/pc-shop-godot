using Godot;

namespace PcShop.Game.Display;

/// <summary>
/// How a hovered cable is highlighted (change 0038; Kieron, 22 Dec 2026: "hover over the floppy ribbon and it hilights a chunk of the floppy power cable too"): by its own shape, not by the boxes the
/// outline pass colours, which a cable's many pieces make far too big. A material laid over each of its drawn boxes tints it in the highlight colour and, in a second pass, draws a rim round it: the back
/// faces of a box grown by the rim's width, so only what shows round the cable is left of them.
/// </summary>
public static class CableHighlight
{
    /// <summary>The width of the rim round a highlighted cable, in metres: about a pixel at the view's usual distance.</summary>
    public const float RimWidth = 0.0015f;

    private const string ShaderPath = "res://shaders/cable_rim.gdshader";

    // Solid enough to show on a black or a yellow lead, which the parts' half-clear tint would hardly change.
    private const float TintAlpha = 0.8f;

    /// <summary>A new overlay material for a hovered cable.</summary>
    public static Material NewMaterial()
    {
        // drawn after the outline pass (priority 0), so that its black edge does not cover the rim
        var rim = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath), RenderPriority = 1 };
        rim.SetShaderParameter("rim_colour", Outlines.HighlightColour);
        rim.SetShaderParameter("rim_width", RimWidth);
        return new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(Outlines.HighlightColour, TintAlpha),
            NextPass = rim,
        };
    }
}
