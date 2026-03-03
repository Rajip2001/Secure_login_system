using Microsoft.AspNetCore.Mvc;


public class AccountController : Controller
{
    private readonly AppDbContext _context;

    public AccountController(AppDbContext context)
    {
        _context = context;
    }

    // Show register/login forms
    public IActionResult Register() => View();
    public IActionResult Login() => View();

    // REGISTER POST
    [HttpPost]
    public IActionResult Register(string username, string password)
    {
        if (password.Length < 8 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsDigit))
        {
            ViewBag.Message = "Password must be at least 8 characters and contain 1 uppercase letter and 1 number.";
            return View();
        }

        if (_context.Users.Any(u => u.Username == username))
        {
            ViewBag.Message = "User already exists!";
            return View();
        }

        User user = new User
        {
            Username = username,
            PasswordHash = PasswordHelper.HashPassword(password),
            FailedAttempts = 0,
            IsLocked = false,
            IsAdmin = false
        };

        _context.Users.Add(user);
        _context.SaveChanges();

        ViewBag.Message = "Registration successful!";
        return View();
    }

    // LOGIN POST
    [HttpPost]
    public IActionResult Login(string username, string password)
    {
        var user = _context.Users.FirstOrDefault(u => u.Username == username);

        if (user == null)
        {
            ViewBag.Message = "Invalid credentials";
            return View();
        }

        if (user.IsLocked)
        {
            ViewBag.Message = "Account locked!";
            return View();
        }

        if (PasswordHelper.VerifyPassword(password, user.PasswordHash))
        {
            user.FailedAttempts = 0;
            _context.SaveChanges();

            // store session
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("IsAdmin", user.IsAdmin.ToString());

            // Admin redirect
            if (user.IsAdmin)
                return RedirectToAction("UserList");

            return RedirectToAction("Dashboard");
        }

        user.FailedAttempts++;
        if (user.FailedAttempts >= 3)
            user.IsLocked = true;

        _context.SaveChanges();
        ViewBag.Message = "Wrong password!";
        return View();
    }

    // DASHBOARD
    public IActionResult Dashboard()
    {
        ViewBag.Username = HttpContext.Session.GetString("Username");
        ViewBag.IsAdmin = HttpContext.Session.GetString("IsAdmin") == "True";
        return View();
    }

    // LOGOUT
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }

    // ADMIN: LIST USERS
    public IActionResult UserList()
    {
        if (HttpContext.Session.GetString("IsAdmin") != "True")
            return Unauthorized();

        return View(_context.Users.ToList());
    }

    // ADMIN: BLOCK USER
    public IActionResult Block(int id)
    {
        if (HttpContext.Session.GetString("IsAdmin") != "True")
            return Unauthorized();

        var user = _context.Users.Find(id);
        if (user == null) return NotFound();

        user.IsLocked = true;
        _context.SaveChanges();

        return RedirectToAction("UserList");
    }

    // ADMIN: UNLOCK USER
    public IActionResult Unlock(int id)
    {
        if (HttpContext.Session.GetString("IsAdmin") != "True")
            return Unauthorized();

        var user = _context.Users.Find(id);
        if (user == null) return NotFound();

        user.IsLocked = false;
        user.FailedAttempts = 0;
        _context.SaveChanges();

        return RedirectToAction("UserList");
    }
}