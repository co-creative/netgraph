"""Downloads SNAP graphs and writes them as dense edge lists shared by every library in the comparison.

Usage: python prepare.py <data folder>

Each graph becomes <name>.edges: a first line "n m", then one "source target weight" line per edge, with vertex ids
renumbered 0..n-1 in order of first appearance and weight ((7 * source + 13 * target) % 9) + 1, an integer from 1
to 9 that every library reads the same way.
"""
import gzip
import sys
import urllib.request
from pathlib import Path

GRAPHS = {
    # Web graph: directed, 875,713 vertices, 5,105,039 edges.
    "web-Google": "https://snap.stanford.edu/data/web-Google.txt.gz",
    # Road network: both directions of every road segment, 1,088,092 vertices, 3,083,796 edges.
    "roadNet-PA": "https://snap.stanford.edu/data/roadNet-PA.txt.gz",
}


def prepare(folder: Path, name: str, url: str) -> None:
    target = folder / f"{name}.edges"
    if target.exists():
        return
    archive = folder / f"{name}.txt.gz"
    if not archive.exists():
        print(f"downloading {url}")
        urllib.request.urlretrieve(url, archive)
    ids: dict[int, int] = {}
    edges: list[tuple[int, int]] = []
    with gzip.open(archive, "rt") as lines:
        for line in lines:
            if line.startswith("#"):
                continue
            a, b = line.split()
            s = ids.setdefault(int(a), len(ids))
            t = ids.setdefault(int(b), len(ids))
            edges.append((s, t))
    with open(target, "w", newline="\n") as out:
        out.write(f"{len(ids)} {len(edges)}\n")
        for s, t in edges:
            out.write(f"{s} {t} {((7 * s + 13 * t) % 9) + 1}\n")
    print(f"{name}: {len(ids)} vertices, {len(edges)} edges")


if __name__ == "__main__":
    data = Path(sys.argv[1])
    data.mkdir(parents=True, exist_ok=True)
    for graph_name, graph_url in GRAPHS.items():
        prepare(data, graph_name, graph_url)
