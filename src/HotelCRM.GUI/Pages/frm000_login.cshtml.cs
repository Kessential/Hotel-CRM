using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F1.1 / UC01: log in and log out (09-giao-dien.md 2.1). Open to anonymous users (Program.cs).
/// The cookie holds only the employee Id; Program.cs reloads the employee on every request.
/// </summary>
public sealed class frm000_loginModel : PageModel
{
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
        if (HttpContext.FindActor() is not null)
        {
            return RedirectToPage("/frm001_main");
        }

        return Page();
    }

    /// <summary>
    /// Checks the two fields, asks AuthService.Login, then signs in with a cookie holding only the employee
    /// Id and goes to ReturnUrl when it is a path inside this app (no open redirect), else to frm001_main.
    /// </summary>
    public IActionResult OnPostLogin()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        Employee actor;
        // TEMPORARY until ErrorHandler.Run exists (P2-M3 waits for TV2's ToastKeys, P2 task 7.5); then this
        // handler becomes ErrorHandler.Run(this, () => ...) and the catch goes. Only refusals are caught:
        // wrong username or password, locked account. Any other error goes on to the error page and the log.
        try
        {
            actor = _auth.Login(Input.Username, Input.Password);
        }
        catch (DomainException exception)
        {
            // Shown on the error line of the login card (09-giao-dien.md 2.1), not tied to one field.
            ModelState.AddModelError(string.Empty, exception.Message);
            return Page();
        }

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

    /// <summary>
    /// Logs out: deletes the cookie and comes back to this page. POST only, with the antiforgery token Razor
    /// Pages checks by default, so another site cannot log the user out with a link or an image.
    /// </summary>
    public IActionResult OnPostLogout()
    {
        // As with SignIn: this request is on the cookie's LogoutPath, so the handler redirects to RedirectUri.
        return SignOut(
            new AuthenticationProperties { RedirectUri = Url.Page("/frm000_login") },
            CookieAuthenticationDefaults.AuthenticationScheme);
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
}
