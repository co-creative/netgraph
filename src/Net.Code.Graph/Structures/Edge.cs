using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Structures;

/// <summary>
/// Default edge implementation for directed graphs.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public readonly record struct Edge<TVertex>(TVertex Source, TVertex Target) : IEdge<TVertex>;
