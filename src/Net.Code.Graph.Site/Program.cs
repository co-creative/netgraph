using Net.Code.Graph.Site;

// Usage: dotnet run --project src/Net.Code.Graph.Site -- <docs folder> <output folder> [--keep <folder>]...
// Builds the documentation site and exits with 1 when any page, link or live graph has a problem.
if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: Net.Code.Graph.Site <docs folder> <output folder> [--keep <folder>]...");
    return 2;
}

var keep = new List<string>();
for (var i = 2; i < args.Length; i++)
{
    if (args[i] == "--keep" && i + 1 < args.Length)
    {
        keep.Add(args[++i]);
    }
    else
    {
        Console.Error.WriteLine($"Unknown argument: {args[i]}");
        return 2;
    }
}

var result = SiteBuilder.Build(args[0], args[1], keep);
foreach (var error in result.Errors)
{
    Console.Error.WriteLine("error: " + error);
}

Console.WriteLine($"{result.PageCount} pages, {result.ViewCount} live graph views, {result.Errors.Count} errors.");
return result.Errors.Count == 0 ? 0 : 1;
