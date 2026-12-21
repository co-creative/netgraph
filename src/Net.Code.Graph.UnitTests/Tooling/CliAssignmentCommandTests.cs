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

    [Test]
    public async Task Assignment_pairs_every_row_with_a_different_column_at_the_lowest_cost()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix jobs.csv", ("jobs.csv", Jobs));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("command").GetString()).IsEqualTo("run assignment");
        await Assert.That(payload.GetProperty("maximize").GetBoolean()).IsFalse();
        await Assert.That(payload.GetProperty("rows").EnumerateArray().Select(row => row.GetString()!)).IsEquivalentTo(["ann", "ben", "cleo"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("columns").EnumerateArray().Select(column => column.GetString()!)).IsEquivalentTo(["paint", "plumb", "wire", "tile"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("pairs").EnumerateArray().Select(pair => $"{pair.GetProperty("row").GetString()}:{pair.GetProperty("column").GetString()}:{pair.GetProperty("cost").GetDouble()}")).IsEquivalentTo(["ann:paint:4", "ben:plumb:3", "cleo:wire:2"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("totalCost").GetDouble()).IsEqualTo(9d);
        await Assert.That(payload.TryGetProperty("verification", out _)).IsFalse();
    }

    [Test]
    public async Task Assignment_potentials_add_up_to_the_total_and_stay_below_every_cost()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix jobs.csv", ("jobs.csv", Jobs));

        var rows = Potentials(payload, "rowPotentials");
        var columns = Potentials(payload, "columnPotentials");
        await Assert.That(Math.Round(rows.Values.Sum() + columns.Values.Sum(), 9)).IsEqualTo(Math.Round(9d, 9));
        await Assert.That(rows["ann"] + columns["plumb"] <= 9).IsTrue();
        await Assert.That(Math.Round(rows["ann"] + columns["paint"], 9)).IsEqualTo(Math.Round(4d, 9));
    }

    [Test]
    public async Task Maximize_finds_the_highest_total_in_the_original_values()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix jobs.csv --maximize", ("jobs.csv", Jobs));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("maximize").GetBoolean()).IsTrue();
        await Assert.That(payload.GetProperty("totalCost").GetDouble()).IsEqualTo(24d);
        foreach (var pair in payload.GetProperty("pairs").EnumerateArray())
        {
            await Assert.That(pair.GetProperty("cost").GetDouble() > 0).IsTrue();
        }
        var rows = Potentials(payload, "rowPotentials");
        var columns = Potentials(payload, "columnPotentials");
        await Assert.That(rows["ann"] + columns["paint"] >= 4).IsTrue();
        await Assert.That(rows.Values.Concat(columns.Values)).DoesNotContain(value => value == 0 && double.IsNegative(value));
    }

    [Test]
    public async Task Quoted_names_keep_their_commas_quotes_and_line_breaks()
    {
        const string Matrix = "\"\",\"tile, floor\",\"say \"\"hi\"\"\"\r\n\"ann\nlee\",1,2\r\nben,3,0.5\r\n";

        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", Matrix));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(payload.GetProperty("columns").EnumerateArray().Select(column => column.GetString()!)).IsEquivalentTo(["tile, floor", "say \"hi\""], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("rows").EnumerateArray().Select(row => row.GetString()!)).IsEquivalentTo(["ann\nlee", "ben"], CollectionOrdering.Matching);
        await Assert.That(payload.GetProperty("totalCost").GetDouble()).IsEqualTo(1.5d);
    }

    [Test]
    public async Task More_rows_than_columns_leaves_rows_unassigned()
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", "w,job\nann,5\nben,2\n"));

        await Assert.That(exitCode).IsEqualTo(0);
        var pair = await Assert.That(payload.GetProperty("pairs").EnumerateArray()).HasSingleItem();
        await Assert.That(pair.GetProperty("row").GetString()).IsEqualTo("ben");
    }

    [Test]
    public async Task Matrix_is_read_from_standard_input()
    {
        var console = new RecordingConsole { Input = new StringReader(Jobs) };

        var exitCode = await GraphCli.RunAsync(["run", "assignment", "--matrix", "-", "--json"], console, new FakeProcessRunner());

        await Assert.That(exitCode).IsEqualTo(0);
        using var document = JsonDocument.Parse(console.OutputText);
        await Assert.That(document.RootElement.GetProperty("totalCost").GetDouble()).IsEqualTo(9d);
    }

    [Test]
    public async Task Text_output_lists_the_pairs()
    {
        var (exitCode, lines) = await CliFlowAndTreeCommandTests.RunTextAsync("run assignment --matrix jobs.csv", ("jobs.csv", Jobs));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(lines).IsEquivalentTo(["objective: minimize", "rows: 3", "columns: 4", "totalCost: 9", "assign: ann -> paint (4)", "assign: ben -> plumb (3)", "assign: cleo -> wire (2)"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("w,paint,plumb\nann,n/a,1\nben,2,3\n")]
    [Arguments("w,paint,plumb\nann,,1\nben,2,3\n")]
    public async Task A_cell_that_is_not_a_number_is_a_parse_error_naming_its_row_and_column(string matrix)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", matrix));

        await Assert.That(exitCode).IsEqualTo(3);
        var error = payload.GetProperty("error");
        await Assert.That(error.GetProperty("code").GetString()).IsEqualTo("graph-parse-error");
        await Assert.That(error.GetProperty("message").GetString()).Contains("'ann'");
        await Assert.That(error.GetProperty("message").GetString()).Contains("'paint'");
        await Assert.That(error.GetProperty("location").GetProperty("line").GetInt32()).IsEqualTo(2);
    }

    [Test]
    public async Task The_location_of_a_bad_cell_is_its_line_whatever_the_names_say()
    {
        var (_, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", "w,paint\nok,1\n\"line 7\",x\n"));

        await Assert.That(payload.GetProperty("error").GetProperty("location").GetProperty("line").GetInt32()).IsEqualTo(3);
    }

    [Test]
    [Arguments("w,paint,plumb\nann,1\n", "plumb")]
    [Arguments("w,paint\nann,1,2\n", "ann")]
    [Arguments("w,paint,paint\nann,1,2\n", "paint")]
    [Arguments("w,paint\nann,1\nann,2\n", "ann")]
    [Arguments("w,paint\n", "no rows")]
    [Arguments("w\nann\n", "no columns")]
    [Arguments("w,paint\n\"ann,1\n", "quote")]
    [Arguments("w,paint\nann,Infinity\n", "ann")]
    public async Task A_malformed_matrix_is_a_parse_error(string matrix, string named)
    {
        var (exitCode, payload) = await CliVerifyTests.RunJsonAsync("run assignment --matrix m.csv", ("m.csv", matrix));

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(payload.GetProperty("error").GetProperty("message").GetString()).Contains(named);
    }

    [Test]
    public async Task A_missing_matrix_file_is_a_usage_error()
    {
        var (exitCode, _) = await CliVerifyTests.RunJsonAsync("run assignment --matrix missing.csv");

        await Assert.That(exitCode).IsEqualTo(1);
    }

    private static Dictionary<string, double> Potentials(JsonElement payload, string name) =>
        payload.GetProperty(name).EnumerateObject().ToDictionary(property => property.Name, property => property.Value.GetDouble(), StringComparer.Ordinal);
}
