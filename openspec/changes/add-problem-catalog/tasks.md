## 1. Catalogue

- [x] 1.1 Catalogue model and loader with tests for loading, unique keys and input kinds (`QuestionCatalogTests`);
  write `docs/questions.json` covering every `PROBLEMS.md` question and every playground ask key
- [x] 1.2 Consistency tests: catalogue against `PROBLEMS.md`, playground keys, `run` commands and docs links
  (`QuestionCatalogConsistencyTests`); fix what they find
- [x] 1.3 Embed in the tool; `graph questions` and `graph questions <key>` with `--json` and schema (`CliQuestionsTests`)

## 2. Advice

- [x] 2.1 `GraphFacts` with tests per fact, lazily computed (`GraphFactsTests`)
- [x] 2.2 `AlgorithmAdvisor` rule per question with tests for every branch and its reasons (`AlgorithmAdvisorTests`)
- [x] 2.3 `graph solve` with `--explain-only` and `--no-verify`, JSON payload and schema; test that `runCommand`
  reproduces `result` (`CliSolveTests`)

## 3. Playground

- [ ] 3.1 Embed the catalogue and link the advisor sources; `Analyses` reads keys and titles from it; reason line
  under the answer (tests in the playground logic classes)

## 4. Docs and finish

- [ ] 4.1 `GRAPH_CLI.md` (`questions`, `solve`, rule tables), `PROBLEMS.md` intro and question keys, a test that the built
  site contains `questions.json`, `docs/ROADMAP.md` drops the catalogue and `solve` sentences, `dev/ARCHITECTURE.md` (linked sources), release notes
- [ ] 4.2 `dotnet build` and `dotnet test` green
