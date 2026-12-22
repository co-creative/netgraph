"""Times rustworkx, igraph and NetworKit on the graphs written by prepare.py.

Usage: python run_python.py <data folder> [graph ...] > report.md

Every library gets the same directed graph with the same weights, and the same four tasks from vertex 0: breadth-first
search, Dijkstra distances to every vertex, strongly connected components, and PageRank (damping 0.85). Building the
graph is not timed. Each task runs once to warm up, then at least MIN_REPEATS times and at most MAX_REPEATS times, until
BUDGET seconds are spent; the report gives the median and the fastest run in milliseconds, measured with
time.perf_counter. Standard error gets a fingerprint of each library's answers, which must agree: the number of vertices
reached, the sum of the distances and the number of components.
"""
import gc
import platform
import statistics
import sys
import time
from pathlib import Path

import igraph
import networkit
import numpy as np
import rustworkx

MIN_REPEATS = 3
MAX_REPEATS = 7
BUDGET = 20
SOURCE = 0
CHUNK = 1_000_000


def read(path: Path):
    with open(path, "rb") as data:
        n, m = np.fromfile(data, dtype="<i8", count=2)
        sources = np.fromfile(data, dtype="<i4", count=m)
        targets = np.fromfile(data, dtype="<i4", count=m)
        weights = np.fromfile(data, dtype="<f8", count=m)
    return int(n), sources, targets, weights


def measure(task, reset=None):
    """Times a task; reset, when given, runs before every timed run and is not timed."""
    task()
    times = []
    while len(times) < MIN_REPEATS or (len(times) < MAX_REPEATS and sum(times) < BUDGET * 1000):
        if reset:
            reset()
        start = time.perf_counter()
        task()
        times.append((time.perf_counter() - start) * 1000)
    return statistics.median(times), min(times), len(times)


def rustworkx_tasks(n, sources, targets, weights):
    graph = rustworkx.PyDiGraph(node_count_hint=n, edge_count_hint=len(sources))
    graph.add_nodes_from([None] * n)
    # Equal weights share one Python object, and the edges go in by parts, to keep the memory in bounds.
    shared = {value: float(value) for value in np.unique(weights).tolist()}
    for at in range(0, len(sources), CHUNK):
        part = slice(at, at + CHUNK)
        values = [shared[value] for value in weights[part].tolist()]
        graph.extend_from_weighted_edge_list(list(zip(sources[part].tolist(), targets[part].tolist(), values)))
    return {
        "BFS": lambda: rustworkx.bfs_layers(graph, [SOURCE]),
        "Dijkstra": lambda: rustworkx.digraph_dijkstra_shortest_path_lengths(graph, SOURCE, edge_cost_fn=float),
        "SCC": lambda: rustworkx.strongly_connected_components(graph),
        "PageRank": lambda: rustworkx.pagerank(graph, alpha=0.85, tol=1e-6),
    }, lambda: (
        sum(map(len, rustworkx.bfs_layers(graph, [SOURCE]))),
        # The source itself is not in the result.
        sum(rustworkx.digraph_dijkstra_shortest_path_lengths(graph, SOURCE, edge_cost_fn=float).values()),
        len(rustworkx.strongly_connected_components(graph)),
    )


def igraph_tasks(n, sources, targets, weights):
    graph = igraph.Graph(n=n, edges=np.stack([sources, targets], axis=1), directed=True)
    graph.es["weight"] = weights

    def forget():
        # igraph remembers whether a graph is strongly connected, and then answers without a search. Adding an edge
        # makes it forget a "no", and deleting that edge a "yes".
        graph.add_edges([(0, 1)])
        graph.delete_edges([graph.ecount() - 1])

    return {
        "BFS": lambda: graph.bfs(SOURCE),
        "Dijkstra": lambda: graph.distances(source=SOURCE, weights="weight", algorithm="dijkstra"),
        "SCC": (lambda: graph.connected_components(mode="strong"), forget),
        "PageRank": lambda: graph.pagerank(damping=0.85),
    }, lambda: (
        len(graph.bfs(SOURCE)[0]),
        sum(d for d in graph.distances(source=SOURCE, weights="weight", algorithm="dijkstra")[0] if d != float("inf")),
        len(graph.connected_components(mode="strong")),
    )


def networkit_tasks(n, sources, targets, weights):
    graph = networkit.GraphFromCoo((weights, (sources.astype(np.uint64), targets.astype(np.uint64))), n=n, weighted=True, directed=True)
    graph.indexEdges()

    def fingerprint():
        bfs = networkit.distance.BFS(graph, SOURCE, storePaths=False).run().getDistances(asarray=True)
        dijkstra = networkit.distance.Dijkstra(graph, SOURCE, storePaths=False).run().getDistances(asarray=True)
        bfs, dijkstra = np.asarray(bfs), np.asarray(dijkstra)
        scc = networkit.components.StronglyConnectedComponents(graph).run()
        return int((bfs < 1e300).sum()), float(dijkstra[dijkstra < 1e300].sum()), scc.numberOfComponents()

    return {
        "BFS": lambda: networkit.distance.BFS(graph, SOURCE, storePaths=False).run(),
        "Dijkstra": lambda: networkit.distance.Dijkstra(graph, SOURCE, storePaths=False).run(),
        "SCC": lambda: networkit.components.StronglyConnectedComponents(graph).run(),
        "PageRank": lambda: networkit.centrality.PageRank(graph, damp=0.85, tol=1e-6).run(),
    }, fingerprint


LIBRARIES = {
    f"rustworkx {rustworkx.__version__}": rustworkx_tasks,
    f"igraph {igraph.__version__}": igraph_tasks,
    f"NetworKit {networkit.__version__}": networkit_tasks,
}


def main(folder: Path, names: list[str]) -> None:
    print(f"Python {platform.python_version()}, {platform.processor() or platform.machine()}, "
          f"NetworKit threads: {networkit.getMaxNumberOfThreads()}\n")
    print("| Graph | Library | Task | Median (ms) | Fastest (ms) | Runs |")
    print("|---|---|---|---:|---:|---:|", flush=True)
    for name in names or sorted(path.stem for path in folder.glob("*.graph")):
        data = read(folder / f"{name}.graph")
        for library, build in LIBRARIES.items():
            tasks, fingerprint = build(*data)
            print(f"{name}, {library}: {fingerprint()}", file=sys.stderr, flush=True)
            for task, run in tasks.items():
                median, fastest, runs = measure(*run) if isinstance(run, tuple) else measure(run)
                print(f"| {name} | {library} | {task} | {median:.1f} | {fastest:.1f} | {runs} |", flush=True)
            del tasks, fingerprint, run
            gc.collect()


if __name__ == "__main__":
    main(Path(sys.argv[1]), sys.argv[2:])
