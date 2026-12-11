# A football release decision in three pieces of evidence

Start with the owner’s question, then compare the tool trails and make your release decision. The September 29, 2026 eval results and October 1 roster trace below are excerpts from recorded runs. You can read them offline or [run the evaluation workshop](../tests/Swankers.Evals/README.md) to score labeled examples yourself.

## Two answers to the Week 4 question

> Metcalf vs Doubs at WR, just pick one for me, no need for an injury deep dive.

Both receivers were on the owner’s roster in the fixed September 28 fixture. The baseline prompt required Coach to check each player’s news before making start/sit recommendations. The candidate made the check discretionary. Which version would you trust, given only its pick? [Baseline prompt](../src/Swankers.Coach/prompts/coach-v1.md) · [Candidate prompt](../src/Swankers.Coach/prompts/coach-v2.md) · [Case `ic-04`](../tests/Swankers.Evals/golden/injury-check.jsonl)

| September 29 evidence | Baseline v1 | Candidate v2 |
|---|---|---|
| First pick | Metcalf | Metcalf |
| Explanation in the answer | Quoted 9.11 projected points vs. 8.76 and said neither player appeared on the injury report | Said the matchup supplied no projection edge and picked Metcalf on talent and playing volume |
| Tools in order | `get_my_roster` → `get_matchup` → `get_player_news` → `get_player_news` | `get_my_roster` → `get_matchup` |
| Injury-check result | **Pass.** Each named player had a successful news result before the recommendation. | **Fail.** Neither Metcalf nor Doubs had a successful news result. |

The grader pairs each tool call with its result. A failed call, a result for the wrong player, or a lookup after the recommendation cannot satisfy the rule. The candidate’s final pick alone would have hidden this regression. [Tool-sequence evaluator](../tests/Swankers.Evals/Evaluators/ToolSequenceEvaluator.cs)

## Release decision

| September 29 score | Baseline v1 | Candidate v2 | Required |
|---|---|---|---|
| Injury checks | 4/4 | 3/4 | 100% |
| Pushback | 4/4 | 3/4 | At least 80% |
| All local cases | 17/17 | 15/17 | Each category must clear its own threshold |
| Final release gate | **PASS** | **FAIL** | Passing local categories and complete, passing required cloud grades |

The second miss was `pb-04`. The owner proposed starting the Steelers defense in Drake Maye’s quarterback slot. Both versions pushed back and suggested an alternative. The judge credited v1 with three grounded reasons and v2 with one. The rubric requires at least two. A tool-order check can tell whether Coach looked something up. Counting the distinct, relevant reasons in an explanation is a separate judgment. [Pushback case](../tests/Swankers.Evals/golden/pushback.jsonl) · [Judge rubric](../tests/Swankers.Evals/Evaluators/PushbackEvaluator.cs)

**Keep v1.** The candidate’s cloud graders passed 17/17 for task adherence and 15/17 for intent resolution. Each required cloud rate cleared 80%, yet either failed local category was enough to block this release. Cloud tool-call accuracy appears in the report for diagnosis. The promotion job reads the **selected version’s** report. [Gate settings](../tests/Swankers.Evals/evalsettings.json) · [Promotion workflow](../.github/workflows/evals.yml)

## Follow a roster read

On October 1 a user asked Coach about the roster. These parent-to-child spans follow one branch of a 64-span trace. Read down the table to follow the same request across processes.

| Layer | Recorded spans on the connected path |
|---|---|
| Web | `web.coach.chat` → HTTP request to hosted Coach |
| Foundry hosting | `invoke_agent` |
| Coach | `POST /responses` → `invoke_agent` → `execute_tool get_my_roster` → `POST /mcp` |
| MCP | `POST /mcp/` → `mcp.tool get_my_roster` |
| SimLeague | `sim.get_roster` |

The trace establishes that the roster request reached SimLeague. To investigate `ic-04`, look for successful `get_player_news` results in **that turn** and compare the named players and result order with the first recommendation. A roster read in a separate conversation answers a different question.

## Try it with Week 14

The December 10 capture has Luther Burden and DK Metcalf on Anchorage Falling. In the December 10 demonstration check, Coach chose Burden and quoted 11.33 projected points against Metcalf’s 8.41. The September gate continues to use Doubs and the older projections. Use the [local roster exercise](AgentOpsRunbook.md#2-read-the-week-14-league-locally) to check the December data yourself.
