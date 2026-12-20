## 1. Site header in the playground

- [x] 1.1 Move the header and the search dialog from `Theme/layout.html` to `Theme/header.html`
- [x] 1.2 `SiteLayout.RenderHeader`: the header for a page the site does not generate, its tab marked current
- [x] 1.3 `SiteBuilder`: fill the `site:header` block of each tab's folder page; fail when the block is missing
- [x] 1.4 Hide the drawer button on `body.layout-playground` (`Theme/site.css`)
- [x] 1.5 Playground: remove the header and the theme toggle from `App.razor` and `playground.js`; add the marked
      block, `layout-playground` and the site's script to `wwwroot/index.html`
- [x] 1.6 Use the site's stylesheet and script in the playground, drop its copy of the header styles, and rename its
      sample tabs and copy button (`sample-tabs`, `sample-copy`), which clashed with the site's `.tabs` and copy
      buttons
- [x] 1.7 Make the playground's base address relative (`./`) and drop the rewrite in `pages.yml`
- [x] 1.8 Tests: the playground gets the header with its tab current; a playground without the block fails the build

## 2. Build and release like the other jhgbrt libraries

- [x] 2.1 Generate `ci.yml`, `pages.yml` and `release.yml` from the shared template
- [x] 2.2 Add `global.json` (SDK 11.0.100) and `tools/build-site.sh`; `pages.yml` runs it
- [x] 2.3 Add `RELEASING.md`
- [x] 2.4 Keep shell scripts LF (`.gitattributes`)

## 3. Verify

- [x] 3.1 Build, test and pack as `ci.yml` does (local run)
- [x] 3.2 `tools/build-site.sh`: no errors, the playground's header lists the site's tabs with Playground current
- [x] 3.3 Open the playground on the built site: same header as a documentation page; search, theme toggle and the
      playground's own controls work

## 4. Work on master; release as an explicit step

- [x] 4.1 `AGENTS.md` and `openspec/config.yaml`: no branches or pull requests, push to `master` (which deploys the
      site); release only through `tools/release.sh`, when asked
- [x] 4.2 `tools/release.sh <version>`: checks, version, release-notes heading and date, build and test, commit, tag,
      atomic push (tried on a throwaway clone)
- [x] 4.3 Site builder: `--version` shown next to the title (linked to the release notes) and put in place of
      `{{version}}`; a placeholder without a version fails the build
- [x] 4.4 `tools/build-site.sh` asks nuget.org for the latest version; `release.yml` deploys the site again once
      nuget.org serves the new one
- [x] 4.5 Install snippets use `{{version}}`; the release notes start with `## Unreleased` where it applies
- [x] 4.6 `RELEASING.md` describes the script
