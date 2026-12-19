using System.Text.Json;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary><c>run assignment</c>: the CSV cost matrix it reads, the assignment it prints, and its errors.</summary>
public sealed class CliAssignmentCommandTests
{
    private const string Jobs = """
        worker,paint,plumb,wire,tile
        ann,4,9,7,6
        ben,6,3,8,5
        cleo,5,8,2,7
        """;

    [Fact]
    public async Task Assignment_pairs_every_row_with_a_different_column_at_the_lowest_cost()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix jobs.csv", ("jobs.csv", Jobs));

        Assert.Equal(0, exitCode);
        Assert.Equal("run assignment", payload.GetProperty("command").GetString());
        Assert.False(payload.GetProperty("maximize").GetBoolean());
        Assert.Equal(["ann", "ben", "cleo"], payload.GetProperty("rows").EnumerateArray().Select(row => row.GetString()));
        Assert.Equal(["paint", "plumb", "wire", "tile"], payload.GetProperty("columns").EnumerateArray().Select(column => column.GetString()));
        Assert.Equal(
            ["ann:paint:4", "ben:plumb:3", "cleo:wire:2"],
            payload.GetProperty("pairs").EnumerateArray().Select(pair => $"{pair.GetProperty("row").GetString()}:{pair.GetProperty("column").GetString()}:{pair.GetProperty("cost").GetDouble()}"));
        Assert.Equal(9d, payload.GetProperty("totalCost").GetDouble());
        Assert.False(payload.TryGetProperty("verification", out _));
    }

    [Fact]
    public async Task Assignment_potentials_add_up_to_the_total_and_stay_below_every_cost()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix jobs.csv", ("jobs.csv", Jobs));

        var rows = Potentials(payload, "rowPotentials");
        var columns = Potentials(payload, "columnPotentials");
        Assert.Equal(9d, rows.Values.Sum() + columns.Values.Sum(), 9);
        Assert.True(rows["ann"] + columns["plumb"] <= 9);
        Assert.Equal(4d, rows["ann"] + columns["paint"], 9);
    }

    [Fact]
    public async Task Maximize_finds_the_highest_total_in_the_original_values()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix jobs.csv --maximize", ("jobs.csv", Jobs));

        Assert.Equal(0, exitCode);
        Assert.True(payload.GetProperty("maximize").GetBoolean());
        Assert.Equal(24d, payload.GetProperty("totalCost").GetDouble());
        Assert.All(payload.GetProperty("pairs").EnumerateArray(), pair => Assert.True(pair.GetProperty("cost").GetDouble() > 0));
        var rows = Potentials(payload, "rowPotentials");
        var columns = Potentials(payload, "columnPotentials");
        Assert.True(rows["ann"] + columns["paint"] >= 4);
        Assert.DoesNotContain(rows.Values.Concat(columns.Values), value => value == 0 && double.IsNegative(value));
    }

    [Fact]
    public async Task Quoted_names_keep_their_commas_quotes_and_line_breaks()
    {
        const string Matrix = "\"\",\"tile, floor\",\"say \"\"hi\"\"\"\r\n\"ann\nlee\",1,2\r\nben,3,0.5\r\n";

        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", Matrix));

        Assert.Equal(0, exitCode);
        Assert.Equal(["tile, floor", "say \"hi\""], payload.GetProperty("columns").EnumerateArray().Select(column => column.GetString()));
        Assert.Equal(["ann\nlee", "ben"], payload.GetProperty("rows").EnumerateArray().Select(row => row.GetString()));
        Assert.Equal(1.5d, payload.GetProperty("totalCost").GetDouble());
    }

    [Fact]
    public async Task More_rows_than_columns_leaves_rows_unassigned()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", "w,job\nann,5\nben,2\n"));

        Assert.Equal(0, exitCode);
        var pair = Assert.Single(payload.GetProperty("pairs").EnumerateArray());
        Assert.Equal("ben", pair.GetProperty("row").GetString());
    }

    [Fact]
    public async Task Matrix_is_read_from_standard_input()
    {
        var console = new RecordingConsole { Input = new StringReader(Jobs) };

        var exitCode = await GraphCli.RunAsync(["run", "assignment", "--matrix", "-", "--json"], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(console.OutputText);
        Assert.Equal(9d, document.RootElement.GetProperty("totalCost").GetDouble());
    }

    [Fact]
    public async Task Text_output_lists_the_pairs()
    {
        var (exitCode, lines) = await CliFlowAndTreeCommandTests.RunTextAsync("run assignment --matrix jobs.csv", ("jobs.csv", Jobs));

        Assert.Equal(0, exitCode);
        Assert.Equal(
            ["objective: minimize", "rows: 3", "columns: 4", "totalCost: 9", "assign: ann -> paint (4)", "assign: ben -> plumb (3)", "assign: cleo -> wire (2)"],
            lines);
    }

    [Theory]
    [InlineData("w,paint,plumb\nann,n/a,1\nben,2,3\n")]
    [InlineData("w,paint,plumb\nann,,1\nben,2,3\n")]
    public async Task A_cell_that_is_not_a_number_is_a_parse_error_naming_its_row_and_column(string matrix)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", matrix));

        Assert.Equal(3, exitCode);
        var error = payload.GetProperty("error");
        Assert.Equal("graph-parse-error", error.GetProperty("code").GetString());
        Assert.Contains("'ann'", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Contains("'paint'", error.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(2, error.GetProperty("location").GetProperty("line").GetInt32());
    }

    [Fact]
    public async Task The_location_of_a_bad_cell_is_its_line_whatever_the_names_say()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", "w,paint\nok,1\n\"line 7\",x\n"));

        Assert.Equal(3, payload.GetProperty("error").GetProperty("location").GetProperty("line").GetInt32());
    }

    [Theory]
    [InlineData("w,paint,plumb\nann,1\n", "plumb")]
    [InlineData("w,paint\nann,1,2\n", "ann")]
    [InlineData("w,paint,paint\nann,1,2\n", "paint")]
    [InlineData("w,paint\nann,1\nann,2\n", "ann")]
    [InlineData("w,paint\n", "no rows")]
    [InlineData("w\nann\n", "no columns")]
    [InlineData("w,paint\n\"ann,1\n", "quote")]
    [InlineData("w,paint\nann,Infinity\n", "ann")]
    public async Task A_malformed_matrix_is_a_parse_error(string matrix, string named)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", matrix));

        Assert.Equal(3, exitCode);
        Assert.Contains(named, payload.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_missing_matrix_file_is_a_usage_error()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run assignment --matrix missing.csv");

        Assert.Equal(1, exitCode);
    }

    private static Dictionary<string, double> Potentials(JsonElement payload, string name) =>
        payload.GetProperty(name).EnumerateObject().ToDictionary(property => property.Name, property => property.Value.GetDouble(), StringComparer.Ordinal);
}
