# search-performance Specification

## Purpose
Which results stay the same when an algorithm gets a faster engine or more threads.

## Requirements

### Requirement: Dijkstra's result does not depend on its queue
A Dijkstra search SHALL return the same distances, parent edges and set of settled vertices whatever priority queue it
uses internally, and SHALL settle equal distances in the order in which they were discovered, for every cost type.

#### Scenario: Same result as with a comparison heap
- **WHEN** the same random graph with many equal distances is searched with a radix heap and with a comparison heap
- **THEN** the distances, parent edges and settle order are equal

#### Scenario: Cost types without a bit order
- **WHEN** weights are `decimal`
- **THEN** the search gives the same paths as with equal `double` weights

### Requirement: PageRank does not depend on threads
PageRank SHALL return bit-for-bit the same scores and the same number of rounds on one thread and on many.

#### Scenario: Sequential and parallel
- **WHEN** a graph is ranked on one thread and on all processors
- **THEN** every score is equal to the last bit and the number of rounds is the same
