# QuikGraph Parity Matrix

## Scope
This matrix tracks behavior parity between selected QuikGraph contracts and `Net.Code.Graph`.

Current focus (Phase `P11`): traversal and shortest-path behavior.

Status legend:
- `parity`: behavior aligned for targeted scenario.
- `partial`: only part of the source behavior is implemented.
- `intentional_divergence`: behavior is intentionally different and documented.

## Traversal

| Category | QuikGraph reference | Net.Code.Graph coverage | Status | Notes |
|---|---|---|---|---|
| Rooted BFS traverses only reachable vertices | `Algorithms/Search/BreadthFirstSearchAlgirthmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Matches rooted-component semantics. |
| Rooted DFS traverses only reachable vertices | `Algorithms/Search/DepthFirstSearchAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Matches rooted-component semantics. |
| Deterministic traversal ordering (insertion order) | Search tests + graph ordering assumptions | `src/Net.Code.Graph.UnitTests/Algorithms/DepthFirstTraversalTests.cs` | parity | Deterministic order based on out-edge enumeration order. |
| Vertex color/state events during traversal | BFS/DFS event-heavy contracts | n/a | intentional_divergence | `Net.Code.Graph` exposes result objects, not color/event pipelines. |
| Process-all-components traversal mode | DFS `ProcessAllComponents` behavior | n/a | intentional_divergence | Current API is explicitly rooted traversal only. |

## Shortest Path

| Category | QuikGraph reference | Net.Code.Graph coverage | Status | Notes |
|---|---|---|---|---|
| Dijkstra line-graph distance/path behavior | `Algorithms/ShortestPath/DijkstraShortestPathAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Includes path reconstruction checks. |
| Dijkstra direct-vs-indirect path behavior | `Algorithms/ShortestPath/DijkstraShortestPathAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Direct lower/equal-cost behavior verified. |
| Dijkstra negative weight rejection | `Algorithms/ShortestPath/DijkstraShortestPathAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Throws `ArgumentOutOfRangeException`. |
| Dijkstra finite-weight enforcement | Weight contract implied in QuikGraph algorithm behavior | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Positive infinity now rejected. |
| A* negative weight rejection | `Algorithms/ShortestPath/AStarShortestPathAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Throws `ArgumentOutOfRangeException`. |
| A* finite-heuristic enforcement | A* heuristic contract (runtime safety) | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Non-finite heuristic values rejected. |
| Bellman-Ford negative-cycle detection | `Algorithms/ShortestPath/BellmanFordShortestPathAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityTraversalAndShortestPathTests.cs` | parity | Reachable negative cycle detection verified. |
| DAG shortest paths | `Algorithms/ShortestPath/DagShortestPathAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityFlowAndDagShortestPathTests.cs` | parity | Acyclic precondition and path behavior covered. |
| Distances collection shape for unreachable vertices | QuikGraph exposes full distance map including unreachable | `src/Net.Code.Graph/Algorithms/ShortestPaths/ShortestPathResult.cs` | intentional_divergence | `Distances` stores reached vertices; `GetDistance` returns `PositiveInfinity` for unreachable targets. |

## Maximum Flow / Minimum Cut

| Category | QuikGraph reference | Net.Code.Graph coverage | Status | Notes |
|---|---|---|---|---|
| Edmonds-Karp simple flow behavior | `Algorithms/MaximumFlow/EdmondsKarpMaximumFlowAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Contracts/QuikGraphParityFlowAndDagShortestPathTests.cs` | parity | Max-flow value and basic scenario parity covered. |
| Negative capacity rejection | `Algorithms/MaximumFlow/EdmondsKarpMaximumFlowAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Algorithms/MaximumFlowAlgorithmsTests.cs` | parity | Rejects non-finite/negative capacities. |
| Source/sink validation | `Algorithms/MaximumFlow/EdmondsKarpMaximumFlowAlgorithmTests.cs` | `src/Net.Code.Graph.UnitTests/Algorithms/MaximumFlowAlgorithmsTests.cs` | parity | Missing vertices and same source/sink checks covered. |

## Interop

| Category | QuikGraph reference | Net.Code.Graph coverage | Status | Notes |
|---|---|---|---|---|
| GraphML key/data read-write support | QuikGraph serialization tests (GraphML key/data contracts) | `src/Net.Code.Graph.UnitTests/Serialization/GraphMlSerializerTests.cs` | partial | Supports graph/node/edge/all keys and `<data>` payloads for the supported subset. |
| Graphviz DOT export package boundary | QuikGraph.Graphviz package behavior | `src/Net.Code.Graph.UnitTests/Serialization/DotSerializerTests.cs` | partial | DOT export implemented in optional `Net.Code.Graph.Graphviz` package; rendering pipeline hooks are deferred. |
| MSAGL bridge package boundary | QuikGraph.MSAGL package behavior | `src/Net.Code.Graph.UnitTests/Serialization/MsaglBridgeTests.cs` | partial | Adapter-driven import/export boundary prototype without direct MSAGL assembly dependency. |

## Follow-up Backlog

1. Expand parity matrix to structure-analysis and MST categories.
2. Port additional QuikGraph contract slices from `Algorithms/Contracts`.
3. Add explicit parity status for GraphML edge-case fixtures.
