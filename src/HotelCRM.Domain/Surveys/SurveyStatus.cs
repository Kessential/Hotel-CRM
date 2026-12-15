namespace HotelCRM.Domain.Surveys;

/// <summary>Status of a satisfaction survey; value of <c>surveys.Status</c>.</summary>
public enum SurveyStatus
{
    /// <summary>"Chờ": created at check-out (L3), not answered yet.</summary>
    Pending,

    /// <summary>"Đã khảo sát": the answers are recorded and never change again (Q5).</summary>
    Completed,
}
