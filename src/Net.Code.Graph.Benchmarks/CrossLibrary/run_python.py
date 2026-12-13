"""Times rustworkx, igraph and NetworKit on the edge lists written by prepare.py.

Usage: python run_python.py <data folder> > report.md

Every library gets the same directed graph with integer weights 1..9, and the same four tasks from vertex 0:
breadth-first search, Dijkstra distances to every vertex, strongly connected components, and PageRank (damping 0.85).
Building the graph is not timed. Each task runs once to warm up, then REPEATS times; the report gives the median and
the fastest run in milliseconds, measured with time.perf_counter.
"""
import platform
import statistics
import sys
import time
from pathlib import Path

import igraph
import networkit
import rustworkx

REPEATS = 7
SOURCE = 0


def read(path: Path):
    with open(path) as lines:
        n, m = map(int, lines.readline().split())
        sources, targets, weights = [], [], []
        for line in lines:
            s, t, w = line.split()
            sources.append(int(s))
            targets.append(int(t))
            weights.append(float(w))
    return n, sources, targets, weights


def measure(task):
    task()
    times = []
    for _ in range(REPEATS):
        start = time.perf_counter()
        task()
        times.append((time.perf_counter() - start) * 1000)
    return statistics.median(times), min(times)


def rustworkx_tasks(n, sources, targets, weights):
    graph = rustworkx.PyDiGraph()
    graph.add_nodes_from(range(n))
    graph.add_edges_from(list(zip(sources, targets, weights)))
    return {
        "BFS": lambda: rustworkx.bfs_layers(graph, [SOURCE]),
        "Dijkstra": lambda: rustworkx.digraph_dijkstra_shortest_path_lengths(graph, SOURCE, edge_cost_fn=float),
        "SCC": lambda: rustworkx.strongly_connected_components(graph),
        "PageRank": lambda: rustworkx.pagerank(graph, alpha=0.85, tol=1e-6),
    }


def igraph_tasks(n, sources, targets, weights):
    graph = igraph.Graph(n=n, edges=list(zip(sources, targets)), directed=True)
    graph.es["weight"] = weights
    return {
        "BFS": lambda: graph.bfs(SOURCE),
        "Dijkstra": lambda: graph.distances(source=SOURCE, weights="weight", algorithm="dijkstra"),
        "SCC": lambda: graph.connected_components(mode="strong"),
        "PageRank": lambda: graph.pagerank(damping=0.85),
    }


def networkit_tasks(n, sources, targets, weights):
    graph = networkit.Graph(n, weighted=True, directed=True)
    for s, t, w in zip(sources, targets, weights):
        graph.addEdge(s, t, w)
    graph.indexEdges()
    return {
        "BFS": lambda: networkit.distance.BFS(graph, SOURCE, storePaths=False).run(),
        "Dijkstra": lambda: networkit.distance.Dijkstra(graph, SOURCE, storePaths=False).run(),
        "SCC": lambda: networkit.components.StronglyConnectedComponents(graph).run(),
        "PageRank": lambda: networkit.centrality.PageRank(graph, damp=0.85, tol=1e-6).run(),
    }


LIBRARIES = {
    f"rustworkx {rustworkx.__version__}": rustworkx_tasks,
    f"igraph {igraph.__version__}": igraph_tasks,
    f"NetworKit {networkit.__version__}": networkit_tasks,
}


def main(folder: Path) -> None:
    print(f"Python {platform.python_version()}, {platform.processor() or platform.machine()}, "
          f"NetworKit threads: {networkit.getMaxNumberOfThreads()}\n")
    print("| Graph | Library | Task | Median (ms) | Fastest (ms) |")
    print("|---|---|---:|---:|---:|")
    for path in sorted(folder.glob("*.edges")):
        data = read(path)
        for library, build in LIBRARIES.items():
            for task, run in build(*data).items():
                median, fastest = measure(run)
                print(f"| {path.stem} | {library} | {task} | {median:.1f} | {fastest:.1f} |", flush=True)


if __name__ == "__main__":
    main(Path(sys.argv[1]))
