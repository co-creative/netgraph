# Assignment

The assignment problem pairs the members of one group with the members of another, such as workers with jobs or taxis with waiting passengers, so that the total cost of the pairs is as small as possible. Each worker takes at most one job and each job goes to at most one worker. The costs form a matrix with a row per worker and a column per job, and `Assignment.Hungarian` solves it with the Hungarian algorithm.

```csharp
using Net.Code.Graph;

int[,] minutes =
{
    { 82, 83, 69, 92 },
    { 77, 37, 49, 92 },
    { 11, 69, 5, 86 },
    { 8, 9, 98, 23 },
};

var plan = Assignment.Hungarian(minutes);
Console.WriteLine(string.Join(", ", plan.ColumnOfRow)); // 2, 1, 0, 3
Console.WriteLine(plan.TotalCost); // 140
```

Worker 0 takes job 2, worker 1 job 1, worker 2 job 0 and worker 3 job 3, for 140 minutes in all. No other way of giving every worker a different job costs less.

## Methods

| Method | Returns |
|---|---|
| `Assignment.Hungarian(costs)` | `AssignmentResult<TCost>`: `ColumnOfRow`, `RowOfColumn`, `Count`, `TotalCost`, `RowPotentials` and `ColumnPotentials`. |

`Assignment` is a static class in the `Net.Code.Graph` namespace, because its input is a matrix rather than a graph. `AssignmentResult<TCost>` lives in `Net.Code.Graph.Algorithms.Matching`, next to the other matching results.

## How it works

The costs may be of any numeric type, such as `int`, `long`, `double` or `decimal`, and may be negative; the result uses the same type. Every cost must be a finite number, and the arithmetic is checked, so a total that does not fit in the type throws `OverflowException` instead of wrapping. To maximize instead, such as total profit, negate the costs.

The matrix does not have to be square. With more columns than rows, every row gets a column and the columns left over have row -1 in `RowOfColumn`. With more rows than columns, every column gets a row and the rows left over have column -1 in `ColumnOfRow`. `Count` is the number of pairs, the smaller of the two dimensions. A pair that must never be chosen can be given a cost larger than the sum of all the others.

The algorithm, the Jonker-Volgenant form of Kuhn and Munkres's method, keeps a price for every row and column and adds one row at a time along the cheapest chain of reassignments, so it never has to try the assignments one by one. Those prices are the `RowPotentials` and `ColumnPotentials` of the result, and they prove the assignment optimal: `Verify(costs)` checks that no row and column price add up to more than the cost of their cell, and that they add up to exactly the cost on every assigned cell, in `O(n · m)` ([Checking results](CHECKING_RESULTS.md)). When several assignments cost the same, it returns the one it finds first in row and column order, the same on every run.

## On the command line

`graph run assignment` reads the cost matrix from a comma-separated values (CSV) file whose first line names the columns and whose other lines start with a row name, such as [workers-jobs.csv](data/workers-jobs.csv):

```text
worker,paint,plumb,wire,tile
ann,4,9,7,6
ben,6,3,8,5
cleo,5,8,2,7
```

```bash
graph run assignment --matrix workers-jobs.csv --verify
```

```text
objective: minimize
rows: 3
columns: 4
totalCost: 9
assign: ann -> paint (4)
assign: ben -> plumb (3)
assign: cleo -> wire (2)
verification: valid (optimal)
```

Three workers share four jobs, so `tile` stays free. `--maximize` finds the highest total instead, such as the most profit, by negating the matrix, and reports the total and the potentials in the values of the file: here 24, with ann on `plumb`, ben on `wire` and cleo on `tile`. `--matrix -` reads the matrix from standard input. With `--json` the answer holds `pairs`, `totalCost`, and `rowPotentials` and `columnPotentials` by name, the prices that prove the total optimal; a cell that is empty or not a number is a parse error that names its row and column ([The graph tool](GRAPH_CLI.md#run)).

## Complexity

`Hungarian` runs in `O(n² · m)` time for `n` rows and `m` columns with `n ≤ m`, which is `O(n³)` for a square matrix, and `O(n + m)` extra memory. It accepts a `CancellationToken` and checks it before each row.

## See also

- [Matching and coloring](MATCHING_AND_COLORING.md), for pairs along the edges of a graph without costs
- [Maximum flow and minimum cut](MAX_FLOW_MIN_CUT.md)
