using LiteDB;

namespace Todo2026.Core.Storage;

// Runs multi-record work all-or-nothing (STORE-02, arch §1.4).
// LiteDB transactions are per thread: work must be synchronous and must materialize its queries
// (no await, no open cursors) before it returns. A nested call joins the transaction that is already open.
public sealed class DataStore(LiteDatabase database)
{
    public T InTransaction<T>(Func<T> work)
    {
        var ownsTransaction = database.BeginTrans();
        try
        {
            var result = work();
            if (ownsTransaction)
            {
                database.Commit();
            }

            return result;
        }
        catch
        {
            if (ownsTransaction)
            {
                database.Rollback();
            }

            throw;
        }
    }

    public void InTransaction(Action work) => InTransaction<bool>(() =>
    {
        work();
        return true;
    });
}
