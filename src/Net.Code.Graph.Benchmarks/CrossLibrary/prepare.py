"""Writes the graphs of the cross-library comparison as binary edge lists that every library reads.

Usage: python prepare.py <data folder> [graph ...]

Needs numpy. Without graph names, prepares all of them. Each graph becomes <name>.graph, little-endian: the number of
vertices and of edges (int64), then all sources (int32), all targets (int32) and all weights (float64). Vertex ids run
from 0, and vertex 0 is the source of every search.

- web-Google, roadNet-PA: from the Stanford Network Analysis Project (SNAP), ids renumbered in order of first
  appearance, weight ((7 * source + 13 * target) % 9) + 1.
- GAP-road: the road network of the GAP Benchmark Suite (all of the USA) with its distances, from the SuiteSparse
  Matrix Collection.
- Kron-21, Urand-21: made by the rules of the GAP Benchmark Suite, whose own graphs have 2^27 vertices: 2^21 vertices,
  2^25 undirected edges in both directions, weights from 1 to 255, random ids.
"""
import gzip
import sys
import tarfile
import urllib.request
from pathlib import Path

import numpy as np

SNAP = "https://snap.stanford.edu/data/{}.txt.gz"
GAP_ROAD = "https://suitesparse-collection-website.herokuapp.com/MM/GAP/GAP-road.tar.gz"
SCALE = 21
EDGES_PER_VERTEX = 16  # Undirected edges, as in GAP's graphs.


def write(target: Path, vertices: int, sources, targets, weights) -> None:
    with open(target, "wb") as out:
        np.array([vertices, len(sources)], dtype="<i8").tofile(out)
        sources.astype("<i4").tofile(out)
        targets.astype("<i4").tofile(out)
        weights.astype("<f8").tofile(out)
    print(f"{target.stem}: {vertices} vertices, {len(sources)} edges", flush=True)


def download(folder: Path, url: str) -> Path:
    archive = folder / url.rsplit("/", 1)[1]
    if not archive.exists():
        print(f"downloading {url}", flush=True)
        partial = archive.with_suffix(".part")
        request = urllib.request.Request(url, headers={"User-Agent": "graph-benchmark"})
        with urllib.request.urlopen(request) as response, open(partial, "wb") as out:
            while block := response.read(1 << 20):
                out.write(block)
        partial.rename(archive)
    return archive


def snap(folder: Path, name: str):
    with gzip.open(download(folder, SNAP.format(name))) as stream:
        text = b"\n".join(line for line in stream.read().split(b"\n") if not line.startswith(b"#"))
    ends = np.fromstring(text, dtype=np.int64, sep=" ")
    _, first, inverse = np.unique(ends, return_index=True, return_inverse=True)
    rank = np.empty(len(first), dtype=np.int64)
    rank[np.argsort(first)] = np.arange(len(first))
    ids = rank[inverse]
    sources, targets = ids[0::2], ids[1::2]
    return len(first), sources, targets, (7 * sources + 13 * targets) % 9 + 1


def gap_road(folder: Path):
    with tarfile.open(download(folder, GAP_ROAD)) as archive:
        stream = archive.extractfile("GAP-road/GAP-road.mtx")
        line = stream.readline()
        if b"coordinate" not in line or b"symmetric" not in line:
            raise ValueError(f"unexpected header: {line!r}")
        while line.startswith(b"%"):
            line = stream.readline()
        vertices, _, stored = map(int, line.split())
        # With the count known, numpy allocates once; without it, this takes many minutes.
        entries = np.fromstring(stream.read(), dtype=np.int64, sep=" ", count=3 * stored).reshape(stored, 3)
    # The matrix is symmetric and stores one half; both directions of a road follow each other here.
    ends = entries[:, :2] - 1
    return (vertices, ends.ravel(), ends[:, ::-1].ravel(), np.repeat(entries[:, 2], 2))


def synthetic(seed: int, kronecker: bool):
    random = np.random.default_rng(seed)
    vertices, count = 1 << SCALE, EDGES_PER_VERTEX << SCALE
    if kronecker:
        a = np.zeros(count, dtype=np.int64)
        b = np.zeros(count, dtype=np.int64)
        for _ in range(SCALE):
            draw = random.random(count)
            a = 2 * a + (draw >= 0.76)
            b = 2 * b + (((draw >= 0.57) & (draw < 0.76)) | (draw >= 0.95))
        shuffled = random.permutation(vertices)
        a, b = shuffled[a], shuffled[b]
    else:
        a, b = random.integers(0, vertices, count), random.integers(0, vertices, count)
    # Vertex 0 trades places with an endpoint of the first edge, so that it is not isolated.
    swap = np.arange(vertices)
    swap[[0, a[0]]] = [a[0], 0]
    ends = np.stack([swap[a], swap[b]], axis=1)
    return vertices, ends.ravel(), ends[:, ::-1].ravel(), np.repeat(random.integers(1, 256, count), 2)


GRAPHS = {
    "web-Google": lambda folder: snap(folder, "web-Google"),
    "roadNet-PA": lambda folder: snap(folder, "roadNet-PA"),
    "GAP-road": gap_road,
    f"Kron-{SCALE}": lambda _: synthetic(1, kronecker=True),
    f"Urand-{SCALE}": lambda _: synthetic(2, kronecker=False),
}

if __name__ == "__main__":
    data = Path(sys.argv[1])
    data.mkdir(parents=True, exist_ok=True)
    for graph in sys.argv[2:] or GRAPHS:
        path = data / f"{graph}.graph"
        if not path.exists():
            write(path, *GRAPHS[graph](data))
