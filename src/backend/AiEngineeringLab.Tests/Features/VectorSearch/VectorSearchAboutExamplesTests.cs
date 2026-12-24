using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.Features.VectorSearch;

/// <summary>
/// The figures of the lab's introductory text show a fixed, invented example stored in the frontend
/// (aboutExamples.json): words as points scattered on a 2D plane, where a shorter straight line stands for a smaller
/// distance. These tests check every value the figures show, so a figure cannot say something the steps it describes
/// would not produce: the exact order and comparisons; the HNSW search over the drawn links (algorithms 2 and
/// 5 of the HNSW paper: greedy with ef = 1 in the upper layers, the search effort in layer 0) and its comparisons; the
/// IVFFlat lists and centers (a k-means result), their ellipses and comparisons; and the recalls with the lab's own
/// <see cref="SearchRun.Recall"/>. The HNSW and IVFFlat code here is a small teaching check, not what pgvector runs.
/// </summary>
public sealed class VectorSearchAboutExamplesTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record PlaneBounds(double MinX, double MaxX, double MinY, double MaxY);

    private sealed record Query(string Id, double[] Position);

    private sealed record Word(string Id, double[] Position, int List, int Layer);

    private sealed record Exact(string[] Order, int Comparisons);

    private sealed record Links(int Layer, string[][] Pairs);

    private sealed record HnswStep(int Layer, string[] Path, string[] AlsoCompared);

    private sealed record Hnsw(string EntryPoint, int SearchEffort, Links[] Links, HnswStep[] Steps, string[] Found, int Comparisons);

    private sealed record Center(int List, double[] Position, double[] Radius);

    private sealed record IvfflatRun(int Probes, int[] Lists, string[] Found, string[] Missed, double Recall, int Comparisons);

    private sealed record Ivfflat(Center[] Centers, IvfflatRun[] Runs);

    private sealed record Examples(PlaneBounds Plane, Query Query, int K, Word[] Words, Exact Exact, Hnsw Hnsw, Ivfflat Ivfflat);

    private static Examples Read()
    {
        var relativePath = Path.Combine("src", "frontend", "src", "features", "vector-search", "aboutExamples.json");
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, relativePath)))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return JsonSerializer.Deserialize<Examples>(File.ReadAllText(Path.Combine(directory.FullName, relativePath)), Json)!;
    }

    private static double Between(double[] a, double[] b) => Math.Sqrt(Math.Pow(a[0] - b[0], 2) + Math.Pow(a[1] - b[1], 2));

    private static double Distance(Examples examples, Word word) => Between(word.Position, examples.Query.Position);

    private static Word Find(Examples examples, string id) => examples.Words.Single(word => word.Id == id);

    [Fact]
    public void Points_AreOnThePlane_ApartFromEachOther_WithDistinctDistancesToTheSearchText()
    {
        var examples = Read();
        var points = examples.Words.Select(word => word.Position).Append(examples.Query.Position).ToArray();

        Assert.All(points, point =>
        {
            Assert.InRange(point[0], examples.Plane.MinX, examples.Plane.MaxX);
            Assert.InRange(point[1], examples.Plane.MinY, examples.Plane.MaxY);
        });
        // The drawing needs some room between points for their names.
        for (var i = 0; i < points.Length; i++)
        {
            for (var j = i + 1; j < points.Length; j++)
            {
                Assert.True(Between(points[i], points[j]) >= 7, $"points {i} and {j} are too close");
            }
        }

        Assert.Equal(examples.Words.Length, examples.Words.Select(word => Math.Round(Distance(examples, word), 6)).Distinct().Count());
    }

    [Fact]
    public void ExactSearch_ComparesEveryWord_AndOrdersThemByDistance()
    {
        var examples = Read();
        var ordered = examples.Words.OrderBy(word => Distance(examples, word)).ToArray();

        Assert.Equal(ordered.Select(word => word.Id), examples.Exact.Order);
        Assert.Equal(["dog", "wolf", "cat"], examples.Exact.Order.Take(examples.K));
        Assert.Equal(examples.Words.Length, examples.Exact.Comparisons);
    }

    /// <summary>The words in a layer: every word whose highest layer is this one or above.</summary>
    private static Word[] Members(Examples examples, int layer) => [.. examples.Words.Where(word => word.Layer >= layer)];

    private static IEnumerable<Word> Neighbors(Examples examples, int layer, Word word) =>
        examples.Hnsw.Links.Single(links => links.Layer == layer).Pairs
            .Where(pair => pair.Contains(word.Id))
            .Select(pair => Find(examples, pair[0] == word.Id ? pair[1] : pair[0]));

    /// <summary>
    /// SEARCH-LAYER (algorithm 2 of the HNSW paper). Returns the ef closest words found, the words in the order the
    /// search expanded them (the path the figure draws) and every word whose distance it calculated.
    /// </summary>
    private static (List<Word> Found, List<Word> Path, HashSet<Word> Compared) SearchLayer(Examples examples, Word entry, int ef, int layer)
    {
        var visited = new HashSet<Word> { entry };
        var candidates = new List<Word> { entry };
        var found = new List<Word> { entry };
        var path = new List<Word>();
        while (candidates.Count > 0)
        {
            var closest = candidates.MinBy(word => Distance(examples, word))!;
            candidates.Remove(closest);
            var furthest = found.MaxBy(word => Distance(examples, word))!;
            if (Distance(examples, closest) > Distance(examples, furthest)) break;
            path.Add(closest);
            foreach (var neighbor in Neighbors(examples, layer, closest))
            {
                if (!visited.Add(neighbor)) continue;
                furthest = found.MaxBy(word => Distance(examples, word))!;
                if (Distance(examples, neighbor) < Distance(examples, furthest) || found.Count < ef)
                {
                    candidates.Add(neighbor);
                    found.Add(neighbor);
                    if (found.Count > ef) found.Remove(found.MaxBy(word => Distance(examples, word))!);
                }
            }
        }

        return ([.. found.OrderBy(word => Distance(examples, word))], path, visited);
    }

    [Fact]
    public void HnswLayers_HaveFewerWordsHigherUp_AndLinkOnlyWordsOfTheirLayer()
    {
        var examples = Read();
        var top = examples.Words.Max(word => word.Layer);

        Assert.Equal(examples.Words.Length, Members(examples, 0).Length);
        for (var layer = 1; layer <= top; layer++)
        {
            Assert.True(Members(examples, layer).Length < Members(examples, layer - 1).Length);
        }

        Assert.Equal(top, Find(examples, examples.Hnsw.EntryPoint).Layer);
        Assert.Equal(Enumerable.Range(0, top + 1).Reverse(), examples.Hnsw.Steps.Select(step => step.Layer));
        foreach (var links in examples.Hnsw.Links)
        {
            var members = Members(examples, links.Layer).Select(word => word.Id).ToHashSet();
            Assert.All(links.Pairs, pair => Assert.True(pair.Length == 2 && members.Contains(pair[0]) && members.Contains(pair[1]) && pair[0] != pair[1]));
            // Every word of the layer has at least one link, so the drawing shows no isolated point.
            Assert.All(members, id => Assert.Contains(links.Pairs, pair => pair.Contains(id)));
        }
    }

    [Fact]
    public void HnswSteps_FollowTheSearchOfThePaper_AndFindTheExactNeighbors()
    {
        // K-NN-SEARCH (algorithm 5): ef = 1 in the upper layers, then the search effort in layer 0.
        var examples = Read();
        var entry = Find(examples, examples.Hnsw.EntryPoint);
        var compared = new HashSet<Word>();
        List<Word> found = [];
        foreach (var step in examples.Hnsw.Steps)
        {
            var ef = step.Layer == 0 ? examples.Hnsw.SearchEffort : 1;
            var (layerFound, path, layerCompared) = SearchLayer(examples, entry, ef, step.Layer);

            // The words this layer compares for the first time without moving to them, which the text names.
            var alsoCompared = layerCompared.Except(compared).Except(path).Select(word => word.Id).Order(StringComparer.Ordinal);
            Assert.Equal(step.AlsoCompared.Order(StringComparer.Ordinal), alsoCompared);
            compared.UnionWith(layerCompared);

            Assert.Equal(step.Path, path.Select(word => word.Id));
            found = layerFound;
            entry = layerFound[0];
        }

        Assert.Equal(examples.Hnsw.Found, found.Take(examples.K).Select(word => word.Id));
        Assert.Equal(examples.Exact.Order.Take(examples.K), examples.Hnsw.Found);
        Assert.Equal(compared.Count, examples.Hnsw.Comparisons);
        Assert.True(examples.Hnsw.Comparisons < examples.Words.Length);
    }

    [Fact]
    public void IvfflatLists_AreAStableKMeansResult_InsideTheirEllipses()
    {
        var examples = Read();

        Assert.Equal(4, examples.Ivfflat.Centers.Length);
        foreach (var center in examples.Ivfflat.Centers)
        {
            // Each center is the mean of its words...
            var members = examples.Words.Where(word => word.List == center.List).ToArray();
            Assert.Equal(members.Average(word => word.Position[0]), center.Position[0], 1e-5);
            Assert.Equal(members.Average(word => word.Position[1]), center.Position[1], 1e-5);
        }

        foreach (var word in examples.Words)
        {
            // ...each word is in the list with the closest center, with no tie...
            var byDistance = examples.Ivfflat.Centers.OrderBy(center => Between(center.Position, word.Position)).ToArray();
            Assert.Equal(word.List, byDistance[0].List);
            Assert.True(Between(byDistance[1].Position, word.Position) > Between(byDistance[0].Position, word.Position), word.Id);

            // ...and the drawn ellipse of its list holds it, while no other ellipse does.
            foreach (var center in examples.Ivfflat.Centers)
            {
                var dx = (word.Position[0] - center.Position[0]) / center.Radius[0];
                var dy = (word.Position[1] - center.Position[1]) / center.Radius[1];
                var inside = dx * dx + dy * dy;
                if (center.List == word.List) Assert.True(inside < 1, $"{word.Id} is not inside list {center.List}");
                else Assert.True(inside > 1, $"{word.Id} is inside the ellipse of list {center.List}");
            }
        }
    }

    [Fact]
    public void IvfflatRuns_CheckTheListsWithTheClosestCenters_AndReportTheLabsRecall()
    {
        var examples = Read();
        var ids = examples.Words.Select((word, index) => (word.Id, Index: (long)index)).ToDictionary(pair => pair.Id, pair => pair.Index);
        var exact = examples.Exact.Order.Take(examples.K).ToArray();
        var centers = examples.Ivfflat.Centers.OrderBy(center => Between(center.Position, examples.Query.Position)).ToArray();

        Assert.Equal([1, 2], examples.Ivfflat.Runs.Select(run => run.Probes));
        foreach (var run in examples.Ivfflat.Runs)
        {
            Assert.Equal(centers.Take(run.Probes).Select(center => center.List), run.Lists);
            var checkedWords = examples.Words.Where(word => run.Lists.Contains(word.List)).ToArray();
            var found = checkedWords.OrderBy(word => Distance(examples, word)).Take(examples.K).Select(word => word.Id).ToArray();
            Assert.Equal(found, run.Found);
            Assert.Equal(exact.Where(id => !found.Contains(id)), run.Missed);
            // The search text is compared with every center, then with every word of the lists checked.
            Assert.Equal(examples.Ivfflat.Centers.Length + checkedWords.Length, run.Comparisons);

            var recall = SearchRunTests.Run("ivfflat", [.. found.Select(id => ids[id])])
                .Recall(SearchRunTests.Run("exact", [.. exact.Select(id => ids[id])]), examples.K, examples.Words.Length);
            Assert.Equal(Math.Round(recall, 4), run.Recall, 1e-12);
        }

        Assert.Equal(["wolf"], examples.Ivfflat.Runs[0].Missed);
        Assert.Empty(examples.Ivfflat.Runs[1].Missed);
    }
}
