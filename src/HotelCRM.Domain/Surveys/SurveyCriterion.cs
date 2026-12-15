using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Surveys;

/// <summary>
/// One criterion of the satisfaction survey (catalog <c>survey_criteria</c>, the rows of BM3): Sạch sẽ,
/// Thái độ phục vụ, Tiện nghi phòng, Ăn uống, Giá trị so với giá tiền. A criterion is retired with
/// <see cref="IsActive"/> instead of being deleted, so old scores keep their criterion.
/// </summary>
public sealed class SurveyCriterion : IEntity
{
    /// <summary>Creates a criterion.</summary>
    /// <param name="id">Id from the database.</param>
    /// <param name="name">Name shown on the survey; required.</param>
    /// <param name="isActive">Whether new answers must score this criterion (Q5).</param>
    /// <exception cref="ValidationException">The name is empty.</exception>
    public SurveyCriterion(int id, string name, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Cần nhập tên tiêu chí khảo sát.");
        }

        Id = id;
        Name = name.Trim();
        IsActive = isActive;
    }

    /// <summary>Identifier given by SQLite.</summary>
    public int Id { get; }

    /// <summary>Name shown on the survey and in error messages.</summary>
    public string Name { get; }

    /// <summary>Whether the criterion is still asked on new surveys.</summary>
    public bool IsActive { get; }
}
