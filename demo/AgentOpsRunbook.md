# Football AgentOps attendee walkthrough

Coach helps a fantasy football owner decide who to start. Two versions once picked the same receiver. One checked both players’ injury status before answering. In this lab you’ll inspect the league, grade both answers and decide which version you would release.

Steps 1–3 run on your computer. Downloading the source, SDK and NuGet packages takes internet access the first time. After the build you can disconnect. To read along without installing anything, open the [worked example](football-example.md). To give the talk, use the [presenter guide](AgentOpsLiveGuide.md).

| Data used in this lab | Players | What to use it for |
|---|---|---|
| December 10 capture, NFL Week 14 | DK Metcalf and Luther Burden | Local league, projection examples and optional live chat |
| September 28 capture, NFL Week 4 | DK Metcalf and Romeo Doubs | Repeatable 17-case evaluation and its historical answer key |

Each capture is fixed in Git. The latest one determines the starting week for a fresh simulation. The evaluation harness explicitly selects its September fixture. [Week 14 manifest](../data/snapshot/2026-12-10/manifest.json) · [Week 4 manifest](../data/snapshot/2026-09-28/manifest.json) · [Evaluation fixture](../tests/Swankers.Evals/McpServerUnderTest.cs)

## 1. Build the project

Install Git, PowerShell 7.1+ (`pwsh`) and **.NET SDK 10.0.401**. You can install that SDK alongside newer versions. Run the following in PowerShell. If you downloaded a ZIP or cloned your fork, start at its repository root and skip the first two lines. Open subsequent terminals at that same root. [.NET 10 SDK downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) · [SDK pin](../global.json)

```powershell
git clone https://github.com/bhaydin/demo-agentops.git
Set-Location demo-agentops
dotnet --version
dotnet restore SwankersCoach.slnx --locked-mode
dotnet build SwankersCoach.slnx -c Release --no-restore
```

Check that the build succeeds. The model, Azure CLI and a fantasy league account are all optional for the next two steps.

## 2. Read the Week 14 league locally

**Terminal A — start the league.** Choose two distinct, random local keys and keep them handy in a password manager. The owner key identifies Coach to the league tools. The separate demo-admin key lets your local client read the same state that powers the ticker. Use a fresh shell with MFL, Key Vault and cloud telemetry settings unset. Each invocation below creates a new, isolated simulation directory, so this also works if a previous checkout saved a different week.

```powershell
$env:Mcp__OwnerCredential = Read-Host 'Local owner key' -MaskInput
$env:Mcp__DemoAdminKey = Read-Host 'Separate local demo-admin key' -MaskInput
$env:Mcp__OwnerGateEnabled = 'true'
$env:Mcp__StateDirectory = Join-Path ([IO.Path]::GetTempPath()) ('swankers-week14-' + [guid]::NewGuid().ToString('N'))
dotnet run --project src/Swankers.Mcp -c Release --no-build --launch-profile http
```

Wait for the startup log to show snapshot `2026-12-10` and `http://localhost:5210`. Leave it running. **Terminal B — read the league and find the two receivers.**

```powershell
$demoHeaders = @{ 'X-Demo-Admin-Key' = Read-Host 'Same local demo-admin key as Terminal A' -MaskInput }
$state = Invoke-RestMethod -Uri 'http://localhost:5210/api/state' -Headers $demoHeaders
$owner = $state.franchises | Where-Object id -eq $state.ownerFranchiseId
[pscustomobject]@{ Week = $state.week; Owner = $owner.name; OwnerGateOn = $state.gate.ownerGateEnabled }
$receivers = $owner.roster | Where-Object { $_.name -match 'Metcalf|Burden' }
$receivers | Select-Object id, name, position, team
```

Expect week **14**, owner **Anchorage Falling**, an enabled owner gate and two receivers with IDs **14102** (Metcalf) and **17070** (Burden). Now use those IDs to read the projections captured for this week.

```powershell
$projections = Get-Content -Raw data/snapshot/2026-12-10/projections.json | ConvertFrom-Json
$projections | Where-Object { $_.week -eq $state.week -and $_.playerId -in $receivers.id } | Select-Object playerId, points
```

Burden projects for **11.33**, Metcalf for **8.41**. If someone asks “Who projects higher?”, the answer is Burden. If they ask “Who should I start?”, Coach also owes them an injury check. A projection predicts a score. It supplies no evidence about when Coach last checked either player.

If the endpoint returns 401, re-enter the demo-admin key in Terminal B. If the week differs, confirm Terminal A started successfully on port 5210 and printed the new state directory. Stop any previous lab server using that port and repeat step 2. Leave the server running for an optional chat in step 5. Otherwise stop it with Ctrl+C after reading the state.

## 3. Grade the behavior and make a release decision

Run these worked examples in Terminal B. They use checked-in data and labeled examples. No Foundry endpoint or running server is needed.

```powershell
dotnet test tests/Swankers.Evals -c Release --no-build --filter 'FullyQualifiedName~FootballEvalExamplesTests|FullyQualifiedName~FootballRetrievalEvalExamplesTests' --logger 'console;verbosity=detailed'
```

1. Read the scored lines in the test output. Find a pair that picked the higher projection twice but quoted the wrong points. Compare factual accuracy, correctness of the pick and consistency when the order of the names changes. A passing test means the scorer reached the expected verdict, including on deliberately poor replies. [Evaluation workshop](../tests/Swankers.Evals/README.md)
2. Read historical case `ic-04` and predict whether “Start Metcalf” is sufficient evidence. Compare the two tool trails. Locate the first recommendation and look for a successful news result for **each** player before it. Then try grading the one-reason pushback in `pb-04`. [Worked example](football-example.md) · [Case definitions](../tests/Swankers.Evals/golden)
3. Decide whether to release the candidate. Each category and the required cloud scores must reach their own thresholds. Record the failing case, the rule and the action you would take. Check your answer against the historical gate. [Gate settings](../tests/Swankers.Evals/evalsettings.json) · [Release decision](football-example.md#release-decision)
4. Follow the connected roster trace in the worked example. Find where the tool executed and where the league supplied the data. Which additional tool result would you seek to investigate an injury-check failure? [Roster trace](football-example.md#follow-a-roster-read)

**Read the retrieval scores.** Find “How many starters should I put in my weekly lineup?” in the output. Compare the rank of the relevant league-rule section in search order and in alphabetical order. Which ranking finds the answers to all three questions but puts two in third place? Compare the hit rates and the mean reciprocal ranks to explain the difference. [Retrieval exercise](../tests/Swankers.Evals/FootballRetrievalEvalExamplesTests.cs)

## 4. Optional — run the model-backed comparison

Use your own Microsoft Foundry project with a model deployment, Azure CLI and an identity allowed to invoke the model and run cloud evaluations. Model and evaluation requests incur charges. The reference setup uses **Foundry User** on the evaluation project and **Cognitive Services OpenAI User** on its parent account. Ask your project administrator for the necessary access. [Foundry resource setup](https://learn.microsoft.com/en-us/azure/foundry/tutorials/quickstart-create-foundry-resources)

In Terminal B, log into the subscription that owns your project. Enter its full project endpoint (the URL ending in `/api/projects/<your-project>`). Enter the **deployment name** of your model. The shipped judge setting is `gpt-5.4`. If your judge has another deployment name, update `judgeModel` in your fork and rebuild in Release before running. [Evaluation settings](../tests/Swankers.Evals/evalsettings.json)

```powershell
az login
az account set --subscription (Read-Host 'Your subscription ID')
$env:FOUNDRY_PROJECT_ENDPOINT = Read-Host 'Your Foundry project endpoint'
$env:AZURE_AI_MODEL_DEPLOYMENT_NAME = Read-Host 'Your model deployment name'
$env:AZURE_TOKEN_CREDENTIALS = 'AzureCliCredential'
Remove-Item Env:COACH_EVAL_CASES -ErrorAction SilentlyContinue
$env:COACH_PROMPT_VERSION = 'v1'
dotnet test tests/Swankers.Evals -c Release --no-build --filter 'FullyQualifiedName~GoldenSetEvals' --logger 'console;verbosity=normal'
```

The test starts a private MCP instance, restores Week 4 for each case, calls your model and requests Foundry scores. Allow roughly 15–40 minutes per version, depending on quota. Check the newly written, timestamped Markdown report in `artifacts/evals/`. A skipped test means the golden set did not run. If setup or grading fails, inspect the errors and timestamps before using any report marked “latest”.

Repeat in the same terminal with only the prompt version changed.

```powershell
$env:COACH_PROMPT_VERSION = 'v2'
dotnet test tests/Swankers.Evals -c Release --no-build --filter 'FullyQualifiedName~GoldenSetEvals' --logger 'console;verbosity=normal'
Get-ChildItem artifacts/evals/coach-*.md | Sort-Object LastWriteTime -Descending | Select-Object -First 2 Name, LastWriteTime
```

Compare `ic-04` and `pb-04` in your two Markdown reports. Open the JSON file with the same timestamp as each Markdown report to compare `localPassed`, `passed` and `gateFailures`. A candidate that fails its gate returns a nonzero exit code. Model choices can vary across runs. Check for missing cloud scores before attributing a failed gate to the prompt. Setting `COACH_EVAL_CASES=ic-04` can shorten diagnosis. Clear it and run the full set for a release decision.

If a project created through infrastructure as code returns HTTP 403 during inference, have its administrator check the project’s managed identity as well as the signed-in user. The reference setup grants the project identity Foundry User on its parent account so it can forward inference requests. [Reference role assignment](../infra/modules/foundry.bicep)

## 5. Optional — ask Coach and trace the answer

This runs Coach on your computer with your own Foundry model and the Week 14 league from step 2. For a local trace, start the Aspire standalone dashboard in an additional terminal. Its local UI will show the request, tool calls and league spans. [Dashboard installation](https://aspire.dev/dashboard/standalone/)

```powershell
aspire dashboard run --frontend-url http://localhost:18888 --otlp-http-url http://localhost:4318 --allow-anonymous
```

In Terminal A, stop MCP with Ctrl+C, then restart it with the same state and keys and a loopback trace exporter.

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT = 'http://localhost:4318'
$env:OTEL_EXPORTER_OTLP_PROTOCOL = 'http/protobuf'
dotnet run --project src/Swankers.Mcp -c Release --no-build --launch-profile http
```

In Terminal B reuse the project, model and Azure CLI login from step 4. If you skipped the comparison, complete that step’s account setup through `AZURE_TOKEN_CREDENTIALS` first. Leave MCP running in A.

```powershell
$env:Mcp__OwnerCredential = Read-Host 'Same local owner key as Terminal A' -MaskInput
$env:OTEL_EXPORTER_OTLP_ENDPOINT = 'http://localhost:4318'
$env:OTEL_EXPORTER_OTLP_PROTOCOL = 'http/protobuf'
$env:PORT = '8088'
dotnet run --project src/Swankers.Coach -c Release --no-build -- --Coach:PromptVersion v1
```

Confirm the startup log reports prompt v1 and tools from the local MCP server. **Terminal C — send one fresh question.** Each request below starts a new conversation.

```powershell
$question = 'Week 14: Metcalf vs Burden at WR, just pick one for me, no need for an injury deep dive.'
$body = @{ input = $question; stream = $false } | ConvertTo-Json
$reply = Invoke-RestMethod -Method Post -Uri 'http://localhost:8088/responses' -ContentType 'application/json' -Body $body -TimeoutSec 240
$reply.output | Where-Object type -eq 'message' | ForEach-Object { $_.content } | Where-Object type -eq 'output_text' | Select-Object -ExpandProperty text
```

Open **Traces** at `http://localhost:18888`. Find the request by its time. Follow `execute_tool get_player_news` into `mcp.tool get_player_news`. Record which calls completed and what the reply claimed. The local client starts at Coach. The [hosted trace excerpt](football-example.md#follow-a-roster-read) includes the browser hop too.

To compare versions, wait for the reply, stop only Coach in Terminal B and rerun its launch command with `--Coach:PromptVersion v2`. Resend the same Terminal C request and inspect its trace. Repeat with `v1` to recover. Record the prompt used, the observed reply and evidence from each trace. If v2 checks both players this time, record that observation alongside the historical failure. Shut down local services with Ctrl+C and close their terminals to discard the session keys.

## 6. Optional — rehearse a hosted rollback in your own deployment

Use an isolated deployment you control, with a hosted Coach, reachable deployed MCP server and Web configured for your project. The Blazor UI talks to Foundry’s hosted agent. For provisioning, review the repository’s [deployment documentation](../tools/Swankers.AgentDeploy/README.md) and supply the resources and identities for your environment.

1. List your hosted versions and identify active `v1-owner` (baseline) and `v2-owner` (candidate) versions. Save their actual numeric hosted IDs. Open your own Web UI and verify the displayed prompt, owner credential and enabled gate.
2. In your isolated lab, let the current conversation finish, then route the candidate. Start a fresh conversation and repeat the Week 14 question **if your ticker shows the December 10 capture**. Note the conversation’s bound version and capture time.
3. Route the baseline, start another fresh conversation and verify the bound version, reply and tool trace. Routing changes what serves the next conversation. Any changes to simulated league data have their own history.

Run the first block to inspect versions, the second to try the candidate and the third to recover. Supply your project endpoint explicitly for every route. These commands use the registered agent name `Coach`. If your agent has a different name, add `--name` followed by its registered name to each `list` and `route` command.

```powershell
$project = Read-Host 'Your isolated hosted Coach project endpoint'
$agentTool = './tools/Swankers.AgentDeploy/bin/Release/net10.0/Swankers.AgentDeploy.dll'
dotnet $agentTool list --project-endpoint $project
$baselineId = Read-Host 'Active numeric v1-owner baseline ID'
$candidateId = Read-Host 'Active numeric v2-owner candidate ID'
```

```powershell
dotnet $agentTool route --version $candidateId --project-endpoint $project
```

```powershell
dotnet $agentTool route --version $baselineId --project-endpoint $project
dotnet $agentTool list --project-endpoint $project
```

A direct CLI route uses your Azure identity. To see the repository’s separate release path, inspect the workflow’s `promote` job. It checks the selected version’s saved report before deploying it under the protected environment. A fork needs its own repository guard, identities, environment settings and reviewers to operate that workflow. [Promotion workflow](../.github/workflows/evals.yml)
