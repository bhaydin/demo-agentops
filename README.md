# Swankers Coach

Two versions of Coach both said “start Metcalf.” One checked the injury report for both receivers before answering. The other skipped the check. This **AgentOps for Real** workshop lets you inspect the evidence, score the answers, and decide which prompt to release. [See the two answers and their tool calls](demo/football-example.md)

## Try it on your machine

Install Git and **.NET SDK 10.0.401**. You can install this version alongside other SDKs. The first restore downloads the pinned packages from NuGet. The exercise runs locally on Windows, macOS, or Linux with the SDK and those packages. It uses bundled data and requires no Azure subscription, league login, or API key. [.NET 10 SDK downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) · [SDK pin](global.json)

```shell
git clone https://github.com/bhaydin/demo-agentops.git
cd demo-agentops
dotnet restore SwankersCoach.slnx --locked-mode
dotnet build SwankersCoach.slnx -c Release --no-restore
dotnet test tests/Swankers.Evals -c Release --no-build --filter "FullyQualifiedName~FootballEvalExamplesTests|FullyQualifiedName~FootballRetrievalEvalExamplesTests" --logger "console;verbosity=detailed"
```

The test output includes example verdicts. Some candidate answers deliberately fail a rubric. The test passes when the evaluator recognizes the failure. Follow the worked examples to see the input, expected behavior, and limits of each evaluation. [Evaluation workshop](tests/Swankers.Evals/README.md)

| What you want to do | What you need | Where to start |
|---|---|---|
| Compare two answers and make a release decision | A browser | [Recorded football case](demo/football-example.md) |
| Run Coach’s league service and inspect your first roster | .NET and PowerShell 7.1+ | [Hands-on attendee lab](demo/AgentOpsRunbook.md#2-read-the-week-14-league-locally) |
| Run model-backed evals or trace a new answer | Your own Microsoft Foundry project, model deployment and Azure sign-in | [Attendee lab](demo/AgentOpsRunbook.md) |
| Present the walkthrough or demonstrate rollback | The checked-in examples, plus your own hosted versions for a live route switch | [Presenter guide](demo/AgentOpsLiveGuide.md) |

## How a turn works

1. A user asks **Coach** about two receivers. Coach combines its versioned prompt with a Microsoft Foundry model through Microsoft Agent Framework.
2. Coach can ask the **MCP server** for the owner's roster, matchup projections and player news. The server enforces credential scope and sends league changes to **SimLeague**. MFL integration uses exports for reads. The local workshop reads the included snapshot.
3. For rules questions, Coach searches the checked-in Markdown by section and returns matching sources. OpenTelemetry spans record the model and tool calls so you can inspect what ran. [Knowledge sources](knowledge/README.md)
4. The eval harness starts its own MCP server and temporary SimLeague. Each case gets a fresh session and league reset. It can check the final choice, the evidence and order of tool results, or a judge's rubric. A full cloud run adds Foundry scores and a version-specific promotion decision. [Evaluation code and examples](tests/Swankers.Evals/README.md)

### Which week am I looking at?

| Data | Example | Why it is used |
|---|---|---|
| [December 10 snapshot](data/snapshot/2026-12-10/manifest.json) · Week 14 | Anchorage Falling has DK Metcalf (8.41 projected points) and Luther Burden (11.33). | A fresh local league and the December presentation use this roster. |
| [September 28 snapshot](data/snapshot/2026-09-28/manifest.json) · Week 4 | Archived case `ic-04` compares DK Metcalf and Romeo Doubs. | The 17-case football eval uses a fixed roster, projections, injuries and answer key so prompt comparisons remain reproducible. |

The snapshots are dated captures. The stage's simulated state persists across requests. Starting the attendee lab with a fresh state directory loads the most recent complete capture. Making a new capture is a maintainer operation. [Snapshot capture instructions](tools/Swankers.SnapshotCapture/README.md)

## Deploy to Azure

The local workshop is the starting point for attendees. For a hosted lab, use your own prepared Azure environment, Key Vault, model deployment and identities. The sample Bicep references the original demo's shared resources. Review those references before provisioning in a different subscription. [Infrastructure](infra/main.bicep) · [Hosted Coach deployment](tools/Swankers.AgentDeploy/README.md)

For operators, the services deploy in two steps. Sign in with `az login` and `azd auth login`, select your own azd environment, and check its location, tags and shared resource references. Once those values are configured, `azd up` provisions and deploys MCP and Web. For an existing environment, `azd deploy mcp` refreshes the service that ships the snapshot. Hosted Coach versions are published and routed separately. [Environment parameters](infra/main.parameters.json) · [Service definitions](azure.yaml) · [Inspect hosted versions](tools/Swankers.AgentDeploy/README.md)

The Blazor web app signs in a presenter, sends chat to the routed **hosted** Coach, and reads the ticker from MCP. The attendee lab uses the local Responses endpoint when running Coach on a laptop. The hosted stage holds credentials for a single demo owner and uses presenter authentication.

Merging a reviewed PR publishes the repo instructions on `main`. The required `build` check runs model-free tests. Hosted agent promotion uses a separately dispatched workflow, a passing report for the selected prompt version, and environment approval. [Build workflow](.github/workflows/build.yml) · [Promotion workflow](.github/workflows/evals.yml) · [Repository and deployment authorization](docs/REPOSITORY-SECURITY.md)

## Source map

| Path | Contents |
|---|---|
| [Swankers.Coach](src/Swankers.Coach) | Prompt versions, agent factory, MCP connection and knowledge search |
| [Swankers.Mcp](src/Swankers.Mcp) and [Swankers.League](src/Swankers.League) | Tools, access checks, confirmation gate, simulation and read-only MFL client |
| [Swankers.Web](src/Swankers.Web) | Presenter sign-in, chat, version header and league ticker |
| [Swankers.Evals](tests/Swankers.Evals) | Hands-on examples, golden cases, graders and release reports |
| [Architecture](docs/ARCHITECTURE.md) and [build plan](docs/BUILD-PLAN.md) | Design decisions, the separate MCP security talk and rehearsal history |
