using HotelCRM.DAL.Sqlite;
using HotelCRM.Domain.Common;

namespace HotelCRM.Tests.Integration;

/// <summary>
/// <see cref="UnitOfWork.Execute{T}"/> when the rollback itself fails (review of 16/12, finding A2): the error of the
/// work must not be lost, and what comes out is a <see cref="DataAccessException"/>, as for every database error.
/// Not one of the TC1 cases of <c>10-kiem-thu.md</c>, so no TC trait.
/// </summary>
public class UnitOfWorkRollbackTests
{
    [Fact]
    public void Execute_RollbackFails_ThrowsDataAccessKeepingBothErrors()
    {
        // Arrange
        using var database = new TestDatabase();
        var failure = new InvalidOperationException("Lỗi giả trong giao dịch.");
        Exception? thrown;
        using (UnitOfWork unitOfWork = database.CreateUnitOfWork())
        {
            // Act: an I/O error during ROLLBACK cannot be produced on demand; closing the connection inside the
            // work (Dispose is public) is the one way to make the rollback that follows fail.
            thrown = Record.Exception(() => unitOfWork.Execute(() =>
            {
                unitOfWork.Dispose();
                throw failure;
            }));
        }

        // Assert: the work's error first, then the rollback's.
        var dataAccess = Assert.IsType<DataAccessException>(thrown);
        var both = Assert.IsType<AggregateException>(dataAccess.InnerException);
        Assert.Equal(2, both.InnerExceptions.Count);
        Assert.Same(failure, both.InnerExceptions[0]);
    }
}
