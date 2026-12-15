namespace HotelCRM.Domain.Common;

/// <summary>
/// The acting employee's role may not perform the operation (rule Q6). Thrown by
/// <c>Employee.EnsureCan…()</c>, which every service calls before doing any work.
/// </summary>
public sealed class AuthorizationException : DomainException
{
    /// <summary>Creates the exception with a message that can be shown to the user.</summary>
    public AuthorizationException(string message)
        : base(message)
    {
    }
}
