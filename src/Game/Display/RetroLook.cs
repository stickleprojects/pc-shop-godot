using Godot;
using PcShop.Core.Config;

namespace PcShop.Game.Display;

/// <summary>
/// The retro colour limit. A top canvas layer draws a full-screen rectangle that reads the finished
/// 640x480 frame and leaves only allowed colours on it (shaders/retro_post.gdshader). The project
/// settings in <see cref="LookSettings"/> choose the mode; <see cref="Apply"/> reads them again.
/// </summary>
public partial class RetroLook : CanvasLayer
{
    private const string ShaderPath = "res://shaders/retro_post.gdshader";
    private const string LutPath = "res://assets/palette/palette_lut.png";
    private const int TopLayer = 100;

    private ShaderMaterial? _material;

    /// <summary>The settings now in effect; null when the project settings are invalid.</summary>
    public LookSettings? Current { get; private set; }

    public override void _Ready()
    {
        Layer = TopLayer;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        _material.SetShaderParameter("palette_lut", GD.Load<Texture2D>(LutPath));
        var cover = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore };
        cover.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(cover);
        Apply();
    }

    /// <summary>Reads the mode and levels from the project settings and gives them to the shader.</summary>
    public void Apply()
    {
        var parsed = LookSettings.Parse(
            (string)ProjectSettings.GetSetting(LookSettings.ModeSetting),
            (long)ProjectSettings.GetSetting(LookSettings.LevelsSetting));
        if (!parsed.IsValid)
        {
            GD.PushError(parsed.Error);
            return;
        }

        Current = parsed.Value;
        _material!.SetShaderParameter("mode", (int)Current.Mode);
        _material.SetShaderParameter("levels", (float)Current.PosteriseLevels);
    }
}
