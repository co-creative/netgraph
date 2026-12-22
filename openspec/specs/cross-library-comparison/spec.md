# cross-library-comparison Specification

## Purpose
What a published comparison with other graph libraries must state, so that readers can check and repeat it.

## Requirements

### Requirement: Comparable and reproducible
A published comparison with other libraries SHALL measure every library on one machine, with the same edge lists, weights
and source vertex, and SHALL name the machine, the library versions, the scripts, and the places where the libraries do
not do the same work. It SHALL report the tasks in which another library is faster.

#### Scenario: Slower than another library
- **WHEN** another library is faster on a graph and task
- **THEN** the table shows both numbers and the text says so

### Requirement: Scaled-down graphs are named as such
A graph that follows a benchmark suite's rules at a smaller size SHALL be named with its scale and SHALL NOT be presented
as the suite's own graph.

#### Scenario: Kronecker graph
- **WHEN** the page shows results on a Kronecker graph of 2^21 vertices
- **THEN** it says that the suite's graph has 2^27 vertices
