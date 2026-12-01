namespace HotelCRM.GUI.Ui;

/// <summary>
/// TempData keys read by the layout to show a toast (B14), either after a redirect or when a POST handler
/// returns <c>Page()</c>: a success toast hides itself, an error toast stays until closed.
/// </summary>
public static class ToastKeys
{
    /// <summary>Message of a completed action.</summary>
    public const string Success = "ToastSuccess";

    /// <summary>Message of an action the Domain refused.</summary>
    public const string Error = "ToastError";
}
