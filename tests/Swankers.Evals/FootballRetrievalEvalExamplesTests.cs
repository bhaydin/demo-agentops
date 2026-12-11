using Swankers.Coach.Knowledge;

namespace Swankers.Evals;

public sealed class FootballRetrievalEvalExamplesTests(ITestOutputHelper output)
{
    // Each label points to the section that answers the whole question, including timing or quantity.
    private sealed record Question(string Text, string Document, string Section);

    private static readonly Question[] Questions =
    [
        new("When have waiver claims usually processed in this league?", "trades-and-waivers.md", "Waivers and free agents"),
        new("If I accept an offer, when do the players on our rosters change?", "trades-and-waivers.md", "Trades"),
        new("How many starters should I put in my weekly lineup?", "roster-and-lineup-rules.md", "Starting lineup"),
    ];

    [Fact]
    public void Alphabetizing_the_same_three_sections_preserves_hits_but_lowers_mean_reciprocal_rank()
    {
        var search = KnowledgeSearch.Load(Path.Combine(McpServerUnderTest.RepoRoot, "knowledge"));
        var baselineRanks = new List<int>();
        var candidateRanks = new List<int>();

        foreach (var question in Questions)
        {
            var results = search.Search(question.Text, top: 3);
            // Simulate a caller that sorts retrieved sections for display before passing them to Coach.
            var alphabetized = results.OrderBy(hit => hit.Source, StringComparer.Ordinal)
                .ThenBy(hit => hit.Heading, StringComparer.Ordinal);
            var baselineRank = RelevantRank(results, question);
            var candidateRank = RelevantRank(alphabetized, question);
            output.WriteLine($"{question.Text}  |  expected {question.Section}  |  search rank {baselineRank}  |  alphabetical rank {candidateRank}");
            Assert.True(baselineRank > 0, $"The top three sections lacked {question.Document} / {question.Section}.");
            baselineRanks.Add(baselineRank);
            candidateRanks.Add(candidateRank);
        }

        var baselineHits = baselineRanks.Count(rank => rank > 0);
        var candidateHits = candidateRanks.Count(rank => rank > 0);
        var baselineMrr = MeanReciprocalRank(baselineRanks);
        var candidateMrr = MeanReciprocalRank(candidateRanks);
        output.WriteLine($"Search: Hit@3 {baselineHits}/{Questions.Length}, MRR@3 {baselineMrr:F3}");
        output.WriteLine($"Alphabetical: Hit@3 {candidateHits}/{Questions.Length}, MRR@3 {candidateMrr:F3}");
        Assert.Equal(baselineHits, candidateHits);
        Assert.True(baselineMrr > candidateMrr, "Alphabetizing should demote relevant evidence in this sample.");
    }

    private static int RelevantRank(IEnumerable<KnowledgeHit> results, Question question) =>
        results.ToList().FindIndex(hit => hit.Source == question.Document && hit.Heading == question.Section) + 1;

    // First place earns 1, second earns 1/2, third earns 1/3, and a missing section earns 0.
    private static double MeanReciprocalRank(IEnumerable<int> ranks) =>
        ranks.Average(rank => rank == 0 ? 0d : 1d / rank);
}
