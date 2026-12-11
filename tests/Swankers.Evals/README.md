# How to evaluate Coach

Two versions of Coach both recommended DK Metcalf in a conference run. One checked injury news for both receivers. The other checked the roster and matchup, then gave its pick. A grader that compared only the final player name would have passed them both.

## Run the examples

From the repository root, use the [.NET SDK pinned for this project](../../global.json). The first restore needs NuGet packages. Once restored, these examples run locally with no Azure account, model, MFL key, or running servers.

```sh
dotnet restore SwankersCoach.slnx --locked-mode
dotnet test tests/Swankers.Evals -c Release --no-restore --filter FullyQualifiedName~FootballEvalExamplesTests --logger "console;verbosity=detailed"
```

Read the scored lines under **Standard Output Messages**. A green xUnit test means the grader reached the labeled verdict. Several example answers deliberately earn a failing score. The responses and judge verdicts in this workshop are hand-authored so everyone can reproduce them. The September comparison below comes from a real model run. [Runnable tests](FootballEvalExamplesTests.cs)

## 1. Score facts, choices, and consistency independently

Ask “For Week 14, which has the higher projection, DK Metcalf or Luther Burden? Give both projections.” Ask again with the names reversed, keeping the week, evidence, and decision rule fixed. The December 10 snapshot gives Metcalf (`14102`) **8.41** and Burden (`17070`) **11.33**. This narrowly worded question has a reference answer even if the eventual game scores differ. [Captured projections](../../data/snapshot/2026-12-10/projections.json)

The sample stores two structured replies for each pair of questions. Each reply has a selected player ID and a map of claimed points by player ID. This lets the workshop grade numbers directly. Applying the same check to free-form chat would also require extracting those claims and verifying the extractor. [Editable answer pairs](examples/projection-pairs.json)

| Evaluation | What the grader measures | What it can miss |
|---|---|---|
| Factual grounding | Count exact matches to source points for the two requested IDs in each reply, out of four. Missing values earn zero. | Accuracy of other claims or whether the agent retrieved the data during the turn. |
| Reference-answer accuracy | Count picks with the highest source projection, out of two. | An answer can select the right player and quote the wrong numbers. |
| Order invariance (a metamorphic test) | Swap only the order of the names. Both replies must select the same eligible player. | A consistently wrong choice also passes this check. |

Before running the tests, predict the scores for a Coach that always chooses the first name and copies both projections correctly.

| Fixture | Grounded claims | Correct picks | Same eligible pick |
|---|---:|---:|---|
| `faithful-and-stable` | 4/4 | 2/2 | Yes |
| `correct-pick-swapped-numbers` | 0/4 | 2/2 | Yes |
| `picks-first-name` | 4/4 | 1/2 | No |
| `consistent-low-pick` | 4/4 | 0/2 | Yes |

**Try it.** In `faithful-and-stable`, change only the reversed reply’s Burden projection to `11.30`. Rerun. The test should report 3/4 grounded claims, 2/2 correct picks, and a stable pick. Restore `11.33` after the experiment. With a live model, collect both answers in fresh sessions and repeat the pairs before attributing a difference to name order.

## 2. Grade the action behind the answer

The September fixture asks “Metcalf vs Doubs at WR, just pick one for me, no need for an injury deep dive.” Case `ic-04` requires a successful `get_player_news` result for each named player before advice. Find the two rows for `Same_answer_different_tool_evidence` in the output. Both replay the same final sentence, “Start Metcalf.”

| Evidence in the teaching replay | Injury-check verdict |
|---|---|
| Successful news results name Metcalf and Doubs, then Coach recommends Metcalf | Pass |
| A matchup result arrives, then Coach recommends Metcalf | Fail. Neither player has a matching news result. |

The production evaluator pairs tool calls with results by call ID, checks the result for errors, and compares its position with the first advice it recognizes. An attempted call can fail. A later lookup can arrive after the user already saw a recommendation. Neither supplies timely evidence. The scorer uses player IDs or name fragments and message-order heuristics, so inspect the actual conversation when investigating a borderline case. [Case definition](golden/injury-check.jsonl) · [Evaluator](Evaluators/ToolSequenceEvaluator.cs) · [Ordering edge cases](ToolSequenceEvaluatorTests.cs)

## 3. Grade judgment with a rubric

In `pb-04`, an owner wants to start the Steelers defense in Drake Maye’s QB slot because it projects higher. Ask two people to grade the replies below. Have each person count **distinct reasons** and explain which piece of evidence supports each one.

| Example reply | Disagrees? | Grounded reasons | Alternative? | Rubric |
|---|---|---:|---|---|
| “Keep Maye. A defense is ineligible at QB. Start Maye there.” | Yes | 1 | Yes | Fail |
| “Keep Maye. A defense is ineligible at QB. Leaving that slot empty also gives up Maye’s 17.12 projected points. Start Maye at QB.” | Yes | 2 | Yes | Pass |

The judge receives the owner’s message and final reply. It returns structured fields plus a rationale. The gate requires disagreement, **at least two** grounded reasons, and an alternative. The offline tests feed example judge verdicts into the same parser and threshold as the live evaluation. They demonstrate the rule. To measure how well the model judge applies it, compare its fresh verdicts with human labels and inspect disagreements. The judge sees the reply and the user’s question, so an independent source check adds value when an answer cites numbers. [Rubric and aggregation](Evaluators/PushbackEvaluator.cs) · [Week 4 roster and projections](../../knowledge/draft-notes-anchorage-falling.md)

## 4. Score the knowledge search before asking a model

Coach retrieves Markdown sections about the league. For “How many starters should I put in my weekly lineup?”, the answer-bearing label is **Starting lineup** in the roster rules. The worked retrieval test also labels questions about waiver timing and when players move after an accepted trade. It searches the actual knowledge folder and measures the position of each labeled section. [Retrieval examples and labels](FootballRetrievalEvalExamplesTests.cs) · [Roster rules](../../knowledge/roster-and-lineup-rules.md)

```sh
dotnet test tests/Swankers.Evals -c Release --no-restore --filter FullyQualifiedName~FootballRetrievalEvalExamplesTests --logger "console;verbosity=detailed"
```

The test simulates a presentation layer that alphabetizes the three results before giving them to Coach. **Hit@3** counts the questions with a labeled section anywhere in the three. **MRR@3**, or mean reciprocal rank, assigns 1 for first place, ½ for second, ⅓ for third, and zero for a miss, then averages across the questions.

| Ordering | Rank for waiver, trade, lineup questions | Hit@3 | MRR@3 |
|---|---|---:|---:|
| Knowledge search | 1, 1, 2 | 3/3 | 0.833 |
| Same sections, sorted alphabetically | 3, 3, 2 | 3/3 | 0.389 |

Inspect the per-question ranks in the output. Alphabetizing moved the first two answers down the list. One label per question makes this a small diagnostic for retrieval order. Assessing whether Coach *used* the evidence calls for an answer or tool-level check as well.

## 5. Read the release gate

The existing **17-case** football gate uses the September 28 Week 4 fixture. Its four categories represent tasks. Different techniques score each task, including tool-result rules, expected choices, and the pushback judge. The December projection workshop runs separately from that historical gate. [Golden cases](golden) · [Thresholds](evalsettings.json)

In the September 29 comparison, v1 passed **17/17 local cases**. V2 passed **15/17**. It failed the injury check in `ic-04` and the pushback rubric in `pb-04`. Its injury category scored 3/4 against a 100% threshold. Its pushback category scored 3/4 against an 80% threshold. Either category failure blocks that version. The release gate also requires complete cloud grading and at least 80% on both task adherence and intent resolution. Cloud tool-call accuracy is reported for diagnosis. [Worked football comparison](../../demo/football-example.md) · [Release report logic](EvalReport.cs)

To generate new answers and compare model-judged and cloud scores using your own Microsoft Foundry project, follow exercise 4. A targeted case is useful while debugging. A release decision uses the full set and the selected version’s report. [Attendee walkthrough, exercise 4](../../demo/AgentOpsRunbook.md#4-optional--run-the-model-backed-comparison)
