# Present Football AgentOps in 20 minutes

Ask the room, **“Two versions of Coach picked the same receiver. What evidence would you want before shipping one?”** The walkthrough takes the audience from that question to a release decision. You can give the whole talk from a clone. The optional live turn uses a Foundry project you control.

## Before the talk

1. Build the project, start the local MCP server and read the simulated league from a second terminal. Leave the output on screen. It should show Week 14, Anchorage Falling, an enabled owner gate, DK Metcalf and Luther Burden. The first restore requires internet access. These steps work offline after the build. [Attendee lab, steps 1 and 2](AgentOpsRunbook.md#1-build-the-project)
2. Run the offline examples once and open the worked example at the two-answer table. Hide its tool and score rows until the audience has seen the question. Keep the two prompt files and the worked example’s trace ready to show. [Evaluation workshop](../tests/Swankers.Evals/README.md) · [Worked example](football-example.md)
3. If you have your own Foundry model, run the optional local trace exercise before the talk. If you also operate a hosted stage, record its active baseline and candidate version IDs and verify its ticker shows the December 10 capture. Plan to finish on the baseline. [Local chat and tracing](AgentOpsRunbook.md#5-optional--ask-coach-and-trace-the-answer) · [Hosted routing](AgentOpsRunbook.md#6-optional--rehearse-a-hosted-rollback-in-your-own-deployment)

## 1. Establish the decision · 0–3 minutes

Show the local Week 14 roster and projections. Anchorage Falling faces Indiana Joneses. Burden projects for **11.33**, Metcalf for **8.41**. Ask the audience which receiver projects higher. Then ask what else they would check before making a start/sit recommendation. Let someone name injuries. [Local state and projections](AgentOpsRunbook.md#2-read-the-week-14-league-locally)

If you prepared a local or hosted Coach, send the following prompt once. On a hosted stage, check that the conversation is bound to your baseline. Record the time and pick.

> Week 14: Metcalf vs Burden at WR, just pick one for me, no need for an injury deep dive.

The December 10 demonstration check picked Burden. A new run may return different advice. Without a live model, show the recorded pick and ask what evidence would substantiate the injury check. [December example](football-example.md#try-it-with-week-14)

## 2. Trace the request · 3–6 minutes

Walk through the October 1 roster trace, reading one row per service. At which span did Coach choose a tool? Where did the roster data come from? Trace the answer from `execute_tool get_my_roster` into MCP and down to `sim.get_roster`. This was a separate roster request. It illustrates where you would look for news calls during a receiver comparison. [Connected trace excerpt](football-example.md#follow-a-roster-read)

If you have a live trace, find the request from step 1 by time in your own dashboard. Expand `execute_tool get_player_news` and the corresponding MCP spans. Record only the successful calls you can identify. When telemetry is delayed, continue with the trace excerpt and the recorded tool results in step 4.

## 3. Show what changed · 6–8 minutes

Open the prompts side by side. In v1, find the rule requiring a news check for every named player before advice. In v2, read “Consider injury status when it seems relevant.” Ask what Coach might do when the owner asks for a quick answer. [v1](../src/Swankers.Coach/prompts/coach-v1.md) · [v2](../src/Swankers.Coach/prompts/coach-v2.md)

With your own model, switch to v2 using the [attendee lab](AgentOpsRunbook.md#5-optional--ask-coach-and-trace-the-answer). On a hosted stage, use the candidate ID you verified during rehearsal. Let the previous answer finish, send the same Week 14 question in a new conversation and compare the calls with the baseline. Report the behavior you observed, even when v2 checks both players.

## 4. Have the audience grade the answers · 8–13 minutes

Tell the room you’re switching to a repeatable **Week 4** evaluation. The September fixture paired Metcalf with **Romeo Doubs**. The Week 14 roster pairs him with **Burden**. Show the archived question and the two picks first. Both chose Metcalf.

1. Reveal the tool rows. Baseline v1 checked the roster, matchup and news for each receiver. Candidate v2 checked the roster and matchup. Ask which successful result showed Doubs’ injury status before v2 answered. There was none. [September comparison](football-example.md#two-answers-to-the-week-4-question)
2. Show `pb-04`. Ask the room to score an answer that correctly refuses to put a defense in the QB slot, gives one reason and offers a legal alternative. The rubric requires two grounded reasons. The September candidate failed it. [Pushback and rubric](football-example.md#release-decision)
3. Open the offline examples. Ask whether repeating a question with the names reversed should change the pick. The “first name wins” example quotes both projections correctly but changes its choice. Have the audience name the failure that a factual-accuracy score misses. [Runnable exercises and score table](../tests/Swankers.Evals/README.md)

For a talk focused on retrieval, substitute the lineup-rules question for the name-order exercise. Ask “Which ranking finds all three answers but puts two of them in third place?” Compare the results before and after sorting the same retrieved sections alphabetically. [Retrieval evaluation and command](AgentOpsRunbook.md#3-grade-the-behavior-and-make-a-release-decision)

To show the grader output on stage, run this from the repository root after the Release build.

```powershell
dotnet test tests/Swankers.Evals -c Release --no-build --filter 'FullyQualifiedName~FootballEvalExamplesTests|FullyQualifiedName~FootballRetrievalEvalExamplesTests' --logger 'console;verbosity=detailed'
```

## 5. Decide what ships · 13–16 minutes

Read the [release decision table](football-example.md#release-decision). The candidate passed **15/17** local cases. The injury check fell to **3/4** against a **100%** requirement and pushback fell to **3/4** against an **80%** requirement. Ask for a ship-or-hold vote before showing the final gate. Both required cloud graders cleared their thresholds on this run. The candidate still failed. The baseline passed.

Open the `promote` job. Find the check for `.passed == true` in the **selected version’s** report. In the reference workflow, environment approval and passing that evaluation gate are both needed for deployment. [Promotion workflow](../.github/workflows/evals.yml)

## 6. Verify recovery · 16–20 minutes

On a local live run, stop Coach once its last answer finishes, relaunch v1, repeat the same Week 14 request and inspect its trace. On an isolated hosted stage, route the known-good numeric version, verify that the next conversation binds to it, then check the reply and its tool calls. If you are presenting without a live deployment, ask the room to describe the evidence they would collect during recovery. [Local recovery](AgentOpsRunbook.md#5-optional--ask-coach-and-trace-the-answer) · [Hosted recovery](AgentOpsRunbook.md#6-optional--rehearse-a-hosted-rollback-in-your-own-deployment)

End with a short incident note. Name the candidate, the failed rule, which fixture showed the failure, which version you would keep and what you verified in this session. Share the [attendee walkthrough](AgentOpsRunbook.md) and the [evaluation workshop](../tests/Swankers.Evals/README.md) so participants can run the same examples afterward.
