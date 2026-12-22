# random-structures Specification

## Purpose
Random walks that remember where they have been, and spanning trees drawn at random.

## Requirements

### Requirement: Vanishing random walk
`VanishingRandomWalk(start, steps, factor, weight, seed)` SHALL choose each edge in proportion to its current weight and
multiply that weight by `factor` once the edge is taken. A factor outside `[0, 1]` SHALL be rejected. The same seed SHALL
give the same walk.

#### Scenario: Factor zero
- **WHEN** the factor is 0
- **THEN** no edge is taken twice, and the walk ends where no unused edge is left

### Requirement: Round-robin walk
`RoundRobinWalk(start, steps)` SHALL take the edges of each vertex in insertion order, one per visit, and start over after
the last. It SHALL NOT use random numbers.

#### Scenario: Two edges
- **WHEN** a vertex with two outgoing edges is visited three times
- **THEN** it takes the first, the second and the first edge

### Requirement: Random spanning trees
`RandomSpanningForest(weight, seed)` SHALL return a spanning tree of every connected component of an undirected graph,
each tree with a probability proportional to the product of its edge weights, and uniform without weights.
`RandomSpanningTree(root, weight, seed)` SHALL do the same for the trees of a directed graph whose edges lead every
vertex to the root, and SHALL throw when a vertex cannot reach it.

#### Scenario: Uniform over all trees
- **WHEN** many forests of a complete graph of four vertices are drawn
- **THEN** each of its 16 spanning trees comes up about equally often

#### Scenario: Unreachable root
- **WHEN** a vertex of a directed graph has no path to the root
- **THEN** the method throws `InvalidOperationException`
