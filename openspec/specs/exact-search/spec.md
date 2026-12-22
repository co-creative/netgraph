# exact-search Specification

## Purpose
Exact answers to hard graph problems: limits on the search, the best answer so far, and what is proved about it.

## Requirements

### Requirement: Limits return the best answer so far
An exact search SHALL accept a time limit and a maximum number of steps, both optional. When a limit is reached it SHALL
return the best valid answer found, a proved lower bound, and an indication that the answer is not proved optimal.
Without limits it SHALL run until its answer is proved. A negative limit SHALL be rejected as an argument error. The
same graph and step limit SHALL always give the same answer.

#### Scenario: No time at all
- **WHEN** a minimum coloring is asked for with a step limit of 0
- **THEN** the result is a proper coloring whose number of colors is at least the reported lower bound

#### Scenario: Cancellation
- **WHEN** the cancellation token is cancelled
- **THEN** the call throws `OperationCanceledException` and returns nothing

### Requirement: Minimum coloring
The library SHALL find a coloring of an undirected graph with the fewest colors, and a clique as evidence for the lower
bound. Verifying the result SHALL claim it optimal only when the clique has as many vertices as the coloring has colors.
A graph with a self-loop SHALL be rejected, because it has no coloring.

#### Scenario: Greedy is not enough
- **WHEN** a bipartite graph whose greedy coloring uses three or more colors is colored
- **THEN** the result has two colors and is optimal

#### Scenario: More colors than the largest clique
- **WHEN** a cycle of five vertices is colored
- **THEN** the result has three colors and is optimal, and verifying it claims only that it is feasible

### Requirement: Hamiltonian cycle
The library SHALL decide whether a directed or undirected graph has a cycle through every vertex exactly once that uses
no edge twice. The result SHALL be the cycle, or that none exists, or that a limit left the question undecided.

#### Scenario: A graph without a Hamiltonian cycle
- **WHEN** the Petersen graph is searched without limits
- **THEN** the result says that no such cycle exists

#### Scenario: Undecided
- **WHEN** a search stops at its limit before finding a cycle
- **THEN** the result says it is undecided, not that no cycle exists

### Requirement: Shortest tour
The library SHALL find the shortest closed walk that visits every vertex of a connected undirected graph with finite,
non-negative weights. A graph that is not connected SHALL be rejected.

#### Scenario: Better than the heuristic
- **WHEN** the heuristic tour of a graph is longer than the shortest one
- **THEN** the exact search returns the shortest one, with a lower bound equal to its cost
