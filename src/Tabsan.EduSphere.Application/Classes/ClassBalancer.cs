namespace Tabsan.EduSphere.Application.Classes;

/// <param name="Score">The student's average (null = no grades yet: does not weigh on a class's average).</param>
/// <param name="Class">The class the student is in (an index), or null.</param>
/// <param name="Fixed">Balancing leaves the student in that class.</param>
public sealed record BalanceStudent(Guid Id, double? Score, bool Support, string? Label, int? Class, bool Fixed);

/// <param name="A">Who the request is for.</param>
public sealed record BalanceLink(Guid A, Guid B, bool Together, bool Must);

/// <summary>
/// Plan M19.9: puts students into classes so that requests marked "must" are kept, classes are the same size with similar
/// averages and their share of students with support plans and of each group, and as many wishes as possible are met —
/// above all that nobody who named friends is without one. Repeatable: the same students and requests give the same classes.
/// Starts from an even spread and improves it by moving and swapping students (simulated annealing), keeping the best found.
/// </summary>
public static class ClassBalancer
{
    private const double OverFull = 2000, BrokenMust = 1000, Size = 50, Average = 30, Support = 8, Group = 6, NoFriend = 15, WishApart = 12, WishTogether = 4;

    public static IReadOnlyDictionary<Guid, int> Balance(IReadOnlyList<BalanceStudent> students, IReadOnlyList<BalanceLink> links, int classes, int maxSize)
    {
        if (classes < 1 || students.Count == 0) return new Dictionary<Guid, int>();
        // The order the rows come in does not matter.
        var s = students.OrderBy(x => x.Id).ToArray();
        var n = s.Length;
        var index = s.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var pairs = links.Where(l => l.A != l.B && index.ContainsKey(l.A) && index.ContainsKey(l.B))
            .Select(l => (A: index[l.A], B: index[l.B], l.Together, l.Must)).Distinct().OrderBy(l => l).ToArray();

        var scored = s.Where(x => x.Score is not null).Select(x => x.Score!.Value).ToList();
        var mean = scored.Count > 0 ? scored.Average() : 0;
        var spread = scored.Count > 1 ? Math.Sqrt(scored.Sum(x => (x - mean) * (x - mean)) / scored.Count) : 0;
        var z = s.Select(x => x.Score is { } v && spread > 0 ? (v - mean) / spread : (double?)null).ToArray();
        var labels = s.Select(x => Key(x.Label)).Where(l => l.Length > 0).Distinct().ToList();
        var label = s.Select(x => labels.IndexOf(Key(x.Label))).ToArray();

        var at = new int[n];
        var counts = new int[classes];
        for (var i = 0; i < n; i++)
        {
            at[i] = s[i].Fixed && s[i].Class is { } c && c >= 0 && c < classes ? c : -1;
            if (at[i] >= 0) counts[at[i]]++;
        }
        var free = Enumerable.Range(0, n).Where(i => at[i] < 0).ToArray();
        foreach (var i in free.OrderByDescending(i => z[i] ?? 0).ThenBy(i => i))
        {
            var c = Array.IndexOf(counts, counts.Min());
            at[i] = c;
            counts[c]++;
        }
        if (classes > 1 && free.Length > 0) at = Improve(at, free, Cost());
        return s.Select((x, i) => (x.Id, at[i])).ToDictionary(x => x.Id, x => x.Item2);

        Func<int[], double> Cost()
        {
            var sum = new double[classes];
            var graded = new int[classes];
            var support = new int[classes];
            var groups = new int[classes, Math.Max(1, labels.Count)];
            var asked = new bool[n];
            var met = new bool[n];
            var even = n / (double)classes;
            var supports = s.Count(x => x.Support) / (double)classes;
            var shares = labels.Select((_, g) => label.Count(l => l == g) / (double)classes).ToArray();
            return where =>
            {
                Array.Clear(counts); Array.Clear(sum); Array.Clear(graded); Array.Clear(support); Array.Clear(groups); Array.Clear(asked); Array.Clear(met);
                for (var i = 0; i < n; i++)
                {
                    var c = where[i];
                    counts[c]++;
                    if (z[i] is { } v) { sum[c] += v; graded[c]++; }
                    if (s[i].Support) support[c]++;
                    if (label[i] >= 0) groups[c, label[i]]++;
                }
                var cost = 0d;
                for (var c = 0; c < classes; c++)
                {
                    cost += Size * (counts[c] - even) * (counts[c] - even) + OverFull * Math.Max(0, counts[c] - maxSize);
                    if (graded[c] > 0) cost += Average * (sum[c] / graded[c]) * (sum[c] / graded[c]);
                    cost += Support * (support[c] - supports) * (support[c] - supports);
                    for (var g = 0; g < shares.Length; g++) cost += Group * (groups[c, g] - shares[g]) * (groups[c, g] - shares[g]);
                }
                foreach (var (a, b, together, must) in pairs)
                {
                    var same = where[a] == where[b];
                    if (together && !must) { asked[a] = true; met[a] |= same; }
                    if (same != together) cost += must ? BrokenMust : together ? WishTogether : WishApart;
                }
                for (var i = 0; i < n; i++) if (asked[i] && !met[i]) cost += NoFriend;
                return cost;
            };
        }

        int[] Improve(int[] start, int[] movable, Func<int[], double> cost)
        {
            var now = (int[])start.Clone();
            var current = cost(now);
            var (best, kept) = (current, (int[])now.Clone());
            var random = new Random(199);
            var steps = Math.Clamp(movable.Length * 400, 4_000, 60_000);
            for (var step = 0; step < steps; step++)
            {
                var heat = 60 * Math.Pow(0.002, step / (double)steps);
                var i = movable[random.Next(movable.Length)];
                var j = movable[random.Next(movable.Length)];
                var (from, other) = (now[i], now[j]);
                var swap = random.Next(3) > 0;
                if (swap && from == other) continue;
                now[i] = swap ? other : (from + 1 + random.Next(classes - 1)) % classes;
                if (swap) now[j] = from;
                var next = cost(now);
                if (next <= current || random.NextDouble() < Math.Exp((current - next) / heat))
                {
                    current = next;
                    if (next >= best - 1e-9) continue;
                    best = next;
                    Array.Copy(now, kept, n);
                }
                else
                {
                    if (swap) now[j] = other;
                    now[i] = from;
                }
            }
            return kept;
        }
    }

    private static string Key(string? label) => (label ?? "").Trim().ToLowerInvariant();
}
