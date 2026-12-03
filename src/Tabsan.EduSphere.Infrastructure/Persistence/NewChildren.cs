using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Infrastructure.Persistence;

internal static class NewChildren
{
    /// <summary>
    /// Saves a changed record together with the rows added to it. New rows have their Id from the start, so that
    /// <c>Update</c> takes them for saved ones and the database finds nothing to change ("expected to affect 1 row(s)").
    /// </summary>
    public static void UpdateWithNew(this ApplicationDbContext db, BaseEntity root, IEnumerable<BaseEntity> children)
    {
        var detect = db.ChangeTracker.AutoDetectChangesEnabled;
        db.ChangeTracker.AutoDetectChangesEnabled = false; // reading the root's entry would already mark the new rows as changed
        try
        {
            if (db.Entry(root).State == EntityState.Detached) { db.Update(root); return; }
            foreach (var child in children.ToList())
                if (db.Entry(child).State == EntityState.Detached) db.Entry(child).State = EntityState.Added;
        }
        finally { db.ChangeTracker.AutoDetectChangesEnabled = detect; }
    }
}
