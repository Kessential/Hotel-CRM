using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Stand-in for the unit of work in service tests without a database: it only runs the work. Commit and
/// rollback are checked on the real <c>UnitOfWork</c> by the integration tests.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public void Execute(Action work)
    {
        work();
    }

    public T Execute<T>(Func<T> work)
    {
        return work();
    }
}
