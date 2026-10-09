using Microsoft.EntityFrameworkCore;

namespace SurvivalsJourneyServer.Data.Persistence;

/// <summary>
/// Trạng thái lưu của một đối tượng: gom các <see cref="TrackedPart"/> dưới một lock chung,
/// để snapshot của cả đối tượng được chụp nhất quán.
/// </summary>
public sealed class PersistenceState
{
    private readonly List<TrackedPart> parts = [];

    internal object Sync { get; } = new();

    public bool HasPendingChanges
    {
        get
        {
            lock (Sync)
            {
                foreach (var part in parts)
                {
                    if (part.HasChanges)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }

    internal void Register(TrackedPart part)
    {
        lock (Sync)
        {
            parts.Add(part);
        }
    }

    internal EntitySnapshot? Take(IPersistentEntity owner)
    {
        lock (Sync)
        {
            List<(TrackedPart, IPartSnapshot)>? taken = null;
            foreach (var part in parts)
            {
                if (part.Take() is { } snapshot)
                {
                    (taken ??= []).Add((part, snapshot));
                }
            }

            return taken is null ? null : new EntitySnapshot(owner, this, taken);
        }
    }

    internal void Restore(EntitySnapshot snapshot)
    {
        lock (Sync)
        {
            foreach (var (part, data) in snapshot.Parts)
            {
                part.Restore(data);
            }
        }
    }
}

/// <summary>Bản chụp các thay đổi chưa lưu của một đối tượng, ghi ở luồng nền.</summary>
internal sealed record EntitySnapshot(
    IPersistentEntity Owner,
    PersistenceState State,
    List<(TrackedPart Part, IPartSnapshot Data)> Parts)
{
    public void Apply(DbContext db)
    {
        foreach (var (_, data) in Parts)
        {
            data.Apply(db);
        }
    }

    public void Restore() => State.Restore(this);
}
