using Microsoft.EntityFrameworkCore;

namespace SurvivalsJourneyServer.Data.Ids;

public sealed class ItemIdSequence : IdSequence<uint>
{
    protected override Task<uint?> QueryMaxAsync(AppDbContext db, CancellationToken cancellationToken)
        => db.Items.MaxAsync(x => (uint?)x.Id, cancellationToken);
}
