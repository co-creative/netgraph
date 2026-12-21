using CoCreative.DocSite;
using Net.Code.Graph.Site;

// Builds the documentation site from docs/ (kit site runs it): <docs folder> <output folder> [--keep <folder>]... [--version <version>].
return DocSite.Run(args, new LiveGraphExtension());
