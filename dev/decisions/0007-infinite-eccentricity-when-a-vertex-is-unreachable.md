# ADR 0007: Infinite eccentricity when a vertex is unreachable

## Context

The eccentricity of a vertex is its largest distance to any other vertex; the radius is the smallest eccentricity, the diameter the largest, and the centers are the vertices whose eccentricity equals the radius. The measurements first ignored vertices that a source could not reach. On a disconnected graph this produced answers that look valid and are not: in a graph with an edge A–B and an isolated vertex Z, Z had eccentricity 0, so the radius was 0 and Z was reported as the only center; in two separate edges A–B and C–D, the diameter was 1. On a directed graph that is not strongly connected, such as a one-way chain, the diameter was the longest finite distance, and the last vertex of the chain, which reaches nothing, had eccentricity 0.

## Decision

A vertex that cannot reach every other vertex has an infinite eccentricity, returned as `double.PositiveInfinity`, which is the textbook definition. Radius, diameter and centers follow from the eccentricities without special cases: a graph that is not connected (directed: not strongly connected) has an infinite diameter, and an infinite radius when no vertex reaches all others, in which case every vertex is a center. A graph with one vertex has eccentricity, radius and diameter 0. The return types were already `double`, so no signature changes.

Throwing, as NetworkX does, was rejected: the measurements are often taken over many graphs, and infinity is an honest, comparable answer that needs no exception handling. Keeping the old rule as an option was also rejected for now; the longest finite shortest path is a different quantity and would get its own name if it is needed.

## Consequences

Code that measured disconnected graphs, or directed acyclic graphs, now receives infinity where it used to receive a finite number, and should check connectivity first (`ConnectedComponents`, `StronglyConnectedComponents`) or measure each component. The XML documentation of every measurement states the rule.
