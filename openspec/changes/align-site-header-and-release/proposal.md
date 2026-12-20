## Why

The playground's menu is written by hand in its page and has drifted from the documentation site's menu: it has its
own copy of the header, without the Get started tab, with a Library tab to a different page than the site's, no theme
toggle, no search, its own copy of the site's header styles, and an absolute base address rewritten by the Pages
workflow. The five jhgbrt libraries (graph, netcsv, netpdf, yadal, diff-match-patch) also build, publish their sites
and release in different ways; this repository used unpinned actions (v4) and the .NET 11 SDK without a `global.json`,
and a Pages workflow that published the playground itself.

## What Changes

- The site build (src/Net.Code.Graph.Site) gives the playground the site's header: the header and the search dialog
  move from `Theme/layout.html` into `Theme/header.html`, and after the pages are written the build replaces the block
  between `<!-- site:header -->` and `<!-- /site:header -->` in the playground's `index.html` with that header, the
  Playground tab marked current. A playground without the block fails the build.
- The playground (src/Net.Code.Graph.Playground) drops its hand-written header and its own theme toggle, loads the
  site's stylesheet and script (`../assets/site.css`, `site.js`), which bring the theme toggle and the search, and
  keeps a minimal fallback header for running it on its own.
- The workflows are the same in the five repositories: `ci.yml` (build, test, pack, packages kept as an artifact),
  `pages.yml` (`tools/build-site.sh`), `release.yml` (on a `v*` tag, environment `release`, trusted publishing), the
  .NET SDK from `global.json`, and the actions pinned to the same commits. Each repository keeps its own extra checks
  as steps.
- `RELEASING.md` describes the same setup and steps in every repository.

## Capabilities

### New Capabilities
- `playground`: the playground's place in the documentation site; for now its header, which is the site's.

### Modified Capabilities
(none)

## Impact

- Code: `src/Net.Code.Graph.Site` (`SiteLayout`, `SiteBuilder`, `Theme/`), `src/Net.Code.Graph.Playground`
  (`App.razor`, `wwwroot/`). No change to the library or its public API.
- Docs site: the playground's menu is the site's; nothing changes on the documentation pages.
- Build and release: `.github/workflows/`, `tools/build-site.sh`, `global.json`, `RELEASING.md`.
- Non-goals: no change to the documentation's content or navigation, no shared package for the site builder (each
  repository keeps its copy, kept identical).
