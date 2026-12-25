using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F1.1 / UC01: log in, change password and log out (09-giao-dien.md 2.1). Open to anonymous users (Program.cs).
/// The cookie holds only the employee Id; Program.cs reloads the employee on every request.
/// </summary>
public sealed class frm000_loginModel : PageModel
{
    /// <summary>TempData key set by <see cref="OnPostLogout"/>, so the login card confirms the logout.</summary>
    public const string LoggedOutKey = "frm000.loggedOut";

    private readonly AuthService _auth;

    /// <summary>Creates the page with the request's AuthService.</summary>
    public frm000_loginModel(AuthService auth)
    {
        _auth = auth;
    }

    /// <summary>The two fields of the login form.</summary>
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>
    /// The page the user wanted before being sent here, from <c>?ReturnUrl=</c>; kept in a hidden field
    /// when the form is posted. Only a path inside this app is followed (<see cref="OnPostLogin"/>).
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    /// <summary>Shows the form, or goes to the home page when someone is already logged in.</summary>
    public IActionResult OnGet()
    {
        return ErrorHandler.Run(this, () =>
            HttpContext.FindActor() is not null ? RedirectToPage("/frm001_main") : Page());
    }

    /// <summary>
    /// Checks the two fields, asks AuthService.Login, then signs in with a cookie holding only the employee
    /// Id and goes to ReturnUrl when it is a path inside this app (no open redirect), else to frm001_main.
    /// </summary>
    public IActionResult OnPostLogin()
    {
        return ErrorHandler.Run(this, Login, ShowErrorOnCard);
    }

    /// <summary>
    /// Logs out: deletes the cookie and comes back to this page. POST only, with the antiforgery token Razor
    /// Pages checks by default, so another site cannot log the user out with a link or an image.
    /// </summary>
    public IActionResult OnPostLogout()
    {
        // As with SignIn: this request is on the cookie's LogoutPath, so the handler redirects to RedirectUri.
        // TempData lives in its own cookie, so the flag survives the sign-out and the redirect.
        TempData[LoggedOutKey] = "1";
        return ErrorHandler.Run(this, () => SignOut(
            new AuthenticationProperties { RedirectUri = Url.Page("/frm000_login") },
            CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>
    /// F1.1.2: the modal <c>_ChangePasswordModal</c> (shown from the top bar of every page) posts here, so F1.1
    /// stays one page (09-giao-dien.md 2.1). This page has no layout, so the handler always goes back to the page
    /// the modal was opened on (<paramref name="returnUrl"/>): with the success toast "Đã đổi mật khẩu.", or with the
    /// field errors in TempData, which make the modal open again with them; a wrong current password is one of them.
    /// Any other refusal is an error toast, and the modal opens again too.
    /// </summary>
    /// <param name="changePassword">
    /// The three fields, under the same <c>Input.</c> prefix as 09 names them. Only their own ModelState entries
    /// are read: the login fields bound on every POST of this page are empty here and not looked at.
    /// </param>
    /// <param name="returnUrl">Path and query of the page the modal was opened on.</param>
    public IActionResult OnPostChangePassword(
        [Bind(Prefix = nameof(Input))] ChangePasswordInput changePassword,
        [FromForm(Name = ChangePasswordReturnField)] string? returnUrl)
    {
        // Only a path inside this app (no open redirect); anything else goes home.
        string back = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Page("/frm001_main")!;
        return ErrorHandler.Run(this, () =>
        {
            // The page is open to anonymous users; without a login there is no password to change.
            if (HttpContext.FindActor() is not Employee actor)
            {
                return RedirectToPage("/frm000_login");
            }

            Dictionary<string, string> errors = ChangePasswordErrors();
            if (errors.Count > 0)
            {
                TempData[ChangePasswordErrorsKey] = errors;
                return LocalRedirect(back);
            }

            try
            {
                _auth.ChangePassword(actor, changePassword.CurrentPassword!, changePassword.NewPassword!);
            }
            catch (BusinessRuleException refusal)
            {
                // The one rule of a password change: the current password is wrong. Said under its box, like the other
                // errors of this form, not in the corner of the page.
                TempData[ChangePasswordErrorsKey] = new Dictionary<string, string>
                {
                    [nameof(ChangePasswordInput.CurrentPassword)] = refusal.Message,
                };
                return LocalRedirect(back);
            }

            TempData[ToastKeys.Success] = "Đã đổi mật khẩu.";
            return LocalRedirect(back);
        }, () =>
        {
            TempData[ChangePasswordErrorsKey] = new Dictionary<string, string>();
            return LocalRedirect(back);
        });
    }

    /// <summary>
    /// TempData key of the change-password errors, field name → message. Present (even empty) means "open the
    /// modal again"; read by <c>Pages/Shared/_ChangePasswordModal.cshtml</c>.
    /// </summary>
    public const string ChangePasswordErrorsKey = "ChangePasswordErrors";

    /// <summary>
    /// Form field of <c>_ChangePasswordModal</c> holding the page to come back to. It starts with "_" because
    /// form.js empties every other hidden field when a modal opens.
    /// </summary>
    public const string ChangePasswordReturnField = "_returnUrl";

    // First error of each change-password field, by field name (CurrentPassword, NewPassword, ConfirmPassword).
    private Dictionary<string, string> ChangePasswordErrors()
    {
        var errors = new Dictionary<string, string>();
        foreach (string field in new[]
                 {
                     nameof(ChangePasswordInput.CurrentPassword),
                     nameof(ChangePasswordInput.NewPassword),
                     nameof(ChangePasswordInput.ConfirmPassword),
                 })
        {
            if (ModelState.TryGetValue($"{nameof(Input)}.{field}", out var entry) && entry.Errors.Count > 0)
            {
                errors[field] = entry.Errors[0].ErrorMessage;
            }
        }

        return errors;
    }

    private IActionResult Login()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Wrong username or password, or a locked account: BusinessRuleException, turned into the card's
        // error line by ShowErrorOnCard.
        Employee actor = _auth.Login(Input.Username, Input.Password);

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, actor.Id.ToString(CultureInfo.InvariantCulture))],
            CookieAuthenticationDefaults.AuthenticationScheme);
        string target = Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : Url.Page("/frm001_main")!;
        // SignIn returns a result instead of awaiting SignInAsync, so the handler stays a Func<IActionResult>
        // for ErrorHandler.Run. The cookie handler writes the cookie and, because this request is on its
        // LoginPath, redirects to RedirectUri.
        return SignIn(
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { RedirectUri = target },
            CookieAuthenticationDefaults.AuthenticationScheme);
    }

    // A refused login is shown on the error line of the login card (09-giao-dien.md 2.1), not as a toast:
    // the message ErrorHandler.Run put in TempData moves to the model state, not tied to one field.
    private IActionResult ShowErrorOnCard()
    {
        if (TempData[ToastKeys.Error] is string message)
        {
            TempData.Remove(ToastKeys.Error);
            ModelState.AddModelError(string.Empty, message);
        }

        return Page();
    }

    /// <summary>Login form fields (InputModel of the GUI, not the Employee entity).</summary>
    public sealed class LoginInput
    {
        /// <summary>Login name, compared without case by AuthService.</summary>
        [Required(ErrorMessage = "Nhập tên đăng nhập.")]
        public string Username { get; set; } = "";

        /// <summary>Password as typed; never stored, logged or sent back to the page.</summary>
        [Required(ErrorMessage = "Nhập mật khẩu.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    /// <summary>Change-password form fields (F1.1.2); never stored, logged or sent back to the page.</summary>
    public sealed class ChangePasswordInput
    {
        /// <summary>The password used now; AuthService checks it against the stored hash.</summary>
        [Required(ErrorMessage = "Nhập mật khẩu hiện tại.")]
        public string? CurrentPassword { get; set; }

        /// <summary>The new password; AuthService checks the length again.</summary>
        [Required(ErrorMessage = "Nhập mật khẩu mới.")]
        [MinLength(Employee.MinPasswordLength, ErrorMessage = "Mật khẩu mới phải có ít nhất 8 ký tự.")]
        public string? NewPassword { get; set; }

        /// <summary>The new password typed again; checked only here (04-quy-tac.md 2.4).</summary>
        [Required(ErrorMessage = "Nhập lại mật khẩu mới.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
        public string? ConfirmPassword { get; set; }
    }
}
