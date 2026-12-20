namespace PcShop.Core.Chassis;

/// <summary>How the case is closed up, as the game layer sees it at the moment of a hand back.</summary>
/// <param name="CoverClosed">True when the cover is back on the case.</param>
/// <param name="ScrewsIn">How many of the cover's screws are in.</param>
/// <param name="ScrewCount">How many cover screws the case has.</param>
public readonly record struct CaseClosure(bool CoverClosed, int ScrewsIn, int ScrewCount);
