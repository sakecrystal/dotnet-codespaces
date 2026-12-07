using Microsoft.EntityFrameworkCore;

namespace SampleApp.Data
{
    /// <summary>How many records of each kind the database holds. Shown on the home page and the privacy page.</summary>
    public sealed record DatabaseCounts(int Users, int ContactMessages, int Greetings)
    {
        public static async Task<DatabaseCounts> ReadAsync(ApplicationDbContext db, CancellationToken cancellationToken)
        {
            return new(
                await db.Users.CountAsync(cancellationToken),
                await db.ContactMessages.CountAsync(cancellationToken),
                await db.Greetings.CountAsync(cancellationToken));
        }
    }
}
