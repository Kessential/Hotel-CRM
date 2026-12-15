namespace HotelCRM.BLL.Services;

/// <summary>Why a previewed customer was left out of a saved campaign (Q11).</summary>
public enum CampaignExclusion
{
    /// <summary>The customer does not belong to the segment on the start date.</summary>
    NotInSegment,

    /// <summary>The customer does not agree to receive offers.</summary>
    NoConsent,

    /// <summary>The customer has a complaint that is still open.</summary>
    OpenComplaint,
}
