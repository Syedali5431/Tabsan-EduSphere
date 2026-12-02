using System.Security.Cryptography;

namespace Tabsan.EduSphere.Application.Sports;

/// <param name="Choices">Best first.</param>
public sealed record SportWish(Guid StudentProfileId, IReadOnlyList<Guid> Choices);

/// <summary>
/// Gives out places in sports: everybody's first choice before anybody's second, and so on. Where more want a sport than there
/// are places, a lot decides — always the same one for a round, so repeating it changes nobody's place without a reason.
/// Students whose choices are all full get none.
/// </summary>
public static class SportAllocator
{
    /// <param name="places">Free places of each sport; null = no limit.</param>
    public static Dictionary<Guid, Guid> Allocate(Guid roundId, IReadOnlyCollection<SportWish> wishes, IReadOnlyDictionary<Guid, int?> places)
    {
        var left = places.ToDictionary(p => p.Key, p => p.Value ?? int.MaxValue);
        var given = new Dictionary<Guid, Guid>();
        var order = wishes.OrderBy(w => Lot(roundId, w.StudentProfileId), StringComparer.Ordinal).ToList();
        for (var rank = 0; rank < wishes.Select(w => w.Choices.Count).DefaultIfEmpty(0).Max(); rank++)
            foreach (var w in order)
            {
                if (given.ContainsKey(w.StudentProfileId) || rank >= w.Choices.Count || left.GetValueOrDefault(w.Choices[rank]) <= 0) continue;
                given[w.StudentProfileId] = w.Choices[rank];
                left[w.Choices[rank]]--;
            }
        return given;
    }

    private static string Lot(Guid roundId, Guid studentId) => Convert.ToHexString(SHA256.HashData([.. roundId.ToByteArray(), .. studentId.ToByteArray()]));
}
