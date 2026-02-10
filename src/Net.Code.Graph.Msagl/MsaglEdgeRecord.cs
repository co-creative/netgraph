namespace Net.Code.Graph.Msagl;

/// <summary>
/// Minimal edge payload used by MSAGL import adapters.
/// </summary>
/// <param name="SourceId">Source node id.</param>
/// <param name="TargetId">Target node id.</param>
/// <param name="Label">Optional edge label.</param>
public readonly record struct MsaglEdgeRecord(string SourceId, string TargetId, string? Label = null);
