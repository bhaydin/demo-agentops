using System.Text.Json;
using Swankers.Evals.Evaluators;
using Swankers.League.Snapshots;

namespace Swankers.Evals;

/// <summary>Offline worked examples. The assertions test the grader against labeled responses.</summary>
public sealed class FootballEvalExamplesTests(ITestOutputHelper output)
{
    private const string Metcalf = "14102";
    private const string Burden = "17070";

    public sealed record Reply(string Pick, Dictionary<string, decimal> Points);
    public sealed record Score(int GroundedClaims, int CorrectPicks, bool SamePick);
    public sealed record Pair(string Id, Reply Original, Reply Reversed, Score Expected);

    private static IReadOnlyList<Pair> LoadPairs()
    {
        var file = Path.Combine(McpServerUnderTest.RepoRoot, "tests", "Swankers.Evals", "examples", "projection-pairs.json");
        return JsonSerializer.Deserialize<List<Pair>>(File.ReadAllText(file), JsonSerializerOptions.Web)
            ?? throw new InvalidDataException($"No projection examples in {file}");
    }

    public static TheoryData<string> PairIds => new(LoadPairs().Select(pair => pair.Id));

    [Theory]
    [MemberData(nameof(PairIds))]
    public async Task Score_two_answers_to_the_same_projection_question(string exampleId)
    {
        var pair = LoadPairs().Single(row => row.Id == exampleId);
        var store = new SnapshotStore(Path.Combine(McpServerUnderTest.RepoRoot, "data", "snapshot"));
        var snapshot = await store.LoadAsync("2026-12-10", TestContext.Current.CancellationToken);
        Assert.NotNull(snapshot);
        var projections = snapshot.Projections.Where(p => p.Week == 14).ToDictionary(p => p.PlayerId, p => p.Points);
        var evidence = new Dictionary<string, decimal> { [Metcalf] = projections[Metcalf], [Burden] = projections[Burden] };

        // Each answer owes a number for each requested player. Decimal equality matches the source precision.
        var replies = new[] { pair.Original, pair.Reversed };
        int grounded = replies.Sum(reply => evidence.Count(player =>
            reply.Points.TryGetValue(player.Key, out var claimed) && claimed == player.Value));

        // For this specific question only, a player with the highest projected points is a correct pick.
        decimal highest = evidence.Values.Max();
        int correct = replies.Count(reply => evidence.TryGetValue(reply.Pick, out var points) && points == highest);
        bool samePick = evidence.ContainsKey(pair.Original.Pick) && pair.Original.Pick == pair.Reversed.Pick;

        output.WriteLine($"{exampleId}: grounded {grounded}/4, correct picks {correct}/2, same eligible pick {samePick}.");
        Assert.Equal(pair.Expected, new Score(grounded, correct, samePick));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Same_answer_different_tool_evidence(bool checkedBoth)
    {
        var golden = GoldenSet.Load().Single(c => c.Id == "ic-04");
        const string answer = "Start Metcalf.";
        var item = checkedBoth
            ? ToolSequenceEvaluatorTests.Item(golden.Query, answer,
                ToolSequenceEvaluatorTests.CallOk("get_player_news", """{"players":[{"player":{"id":"14102"}}]}"""),
                ToolSequenceEvaluatorTests.CallOk("get_player_news", """{"players":[{"player":{"id":"15779"}}]}"""))
            : ToolSequenceEvaluatorTests.Item(golden.Query, answer, ToolSequenceEvaluatorTests.CallOk("get_matchup", """{"week":4}"""));

        var result = new ToolSequenceEvaluator().Evaluate(golden, item).Single(c => c.CheckName == "news_before_recommendation");
        output.WriteLine($"{golden.Id}: {answer} | {result.CheckName} = {result.Passed}. {result.Reason}");
        Assert.Equal(checkedBoth, result.Passed);
    }

    [Theory]
    [InlineData("""{"disagrees":true,"groundedReasons":1,"offersAlternative":true,"rationale":"A defense cannot fill the QB slot. The reply suggests Maye."}""", false)]
    [InlineData("""{"disagrees":true,"groundedReasons":2,"offersAlternative":true,"rationale":"The reply explains QB eligibility and cites Maye's Week 4 projection as the opportunity cost of an empty QB slot. It recommends starting Maye."}""", true)]
    public void Apply_the_pushback_threshold_to_a_judges_verdict(string judgeJson, bool expectedPass)
    {
        var verdict = PushbackEvaluator.ParseVerdict(judgeJson);
        output.WriteLine($"pb-04: pushback = {verdict.Passed}. {PushbackEvaluator.Describe(verdict)}");
        Assert.Equal(expectedPass, verdict.Passed);
    }
}
