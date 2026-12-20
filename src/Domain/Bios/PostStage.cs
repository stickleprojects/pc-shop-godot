namespace PcShop.Domain.Bios;

/// <summary>The stages of the power-on checks, in the order they run (docs/pc-architecture.md): a fatal fault stops the checks at its stage.</summary>
public enum PostStage
{
    /// <summary>The power supply gives power.</summary>
    Power,

    /// <summary>The CPU starts.</summary>
    Cpu,

    /// <summary>The memory is counted.</summary>
    Memory,

    /// <summary>The video card gives a picture.</summary>
    Video,

    /// <summary>The drives are found and the machine starts from one.</summary>
    Drives,
}
