namespace HotelCRM.Domain.Interfaces;

/// <summary>An object that is stored in a table and identified by an integer.</summary>
public interface IEntity
{
    /// <summary>Identifier, unique within the entity type; assigned by SQLite when the row is inserted.</summary>
    int Id { get; }
}
