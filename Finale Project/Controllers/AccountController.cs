using Azure.Core;
using Finale_Project.Models;
using Finale_Project.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;


namespace Finale.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _config;
        private readonly BookstoreContext _context;
        private readonly IHttpClientFactory _clientFactory;
        private readonly IVnPayService _vnPayService;
        private readonly string PAYPAL_CLIENT_ID = "AVVqUb27D3zdEk41KJ5BGN0tntPNb21dLxYa17xoYDKf3sFCy_k0lAEqM5mmQqg1SR70R668UdiU37Ka";
        private readonly string PAYPAL_SECRET = "EEmZ1moLjyhuvV1bRTak5PbqL26X0niZ-0H1cVUmx7hl9NhhIAJ5Pzp7HMjMXzG92rVQPuCks6z3bU3Z"; 
        private readonly string PAYPAL_API = "https://api-m.sandbox.paypal.com";

        private async Task<string> GetPaypalToken()
        {
            var client = _clientFactory.CreateClient();

            var byteArray = Encoding.UTF8.GetBytes($"{PAYPAL_CLIENT_ID}:{PAYPAL_SECRET}");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            var data = new StringContent("grant_type=client_credentials", Encoding.UTF8, "application/x-www-form-urlencoded");

            var response = await client.PostAsync($"{PAYPAL_API}/v1/oauth2/token", data);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("access_token").GetString();
        }

        public AccountController(BookstoreContext context, IHttpClientFactory clientFactory, IConfiguration config, IVnPayService vnPayService)
        {
            _context = context;
            _config = config;
            _clientFactory = clientFactory;
            _vnPayService = vnPayService;
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(Register model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrEmpty(model.Password))
            {
                ModelState.AddModelError(nameof(model.Password), "Password is required");
                return View(model);
            }

            if (_context.Users.Any(u => u.Username == model.Username))
            {
                ModelState.AddModelError(nameof(model.Username), "Username already exists");
                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                PasswordHash = HashPassword(model.Password),
                Role = "customer"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return RedirectToAction("Login");
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(Login model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrEmpty(model.Password))
            {
                ModelState.AddModelError(nameof(model.Password), "Password is required");
                return View(model);
            }

            var hashedPassword = HashPassword(model.Password);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == model.Username && u.PasswordHash == hashedPassword);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTime.UtcNow.AddMinutes(30)
            });
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        public IActionResult AddBalance()
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("Login");

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreatePaypalOrder([FromBody] JsonElement payload)
        {
            string amountStr = payload.GetProperty("value").GetString();
            string currency = payload.GetProperty("currency_code").GetString();

            if (!decimal.TryParse(amountStr, out decimal amount))
                return BadRequest("Invalid amount format.");

            var token = await GetPaypalToken();
            var client = _clientFactory.CreateClient();

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var orderBody = new
            {
                intent = "CAPTURE",
                purchase_units = new[]
                {
            new
            {
                amount = new
                {
                    currency_code = currency,
                    value = amount.ToString("0.00")
                }
            }
        }
            };

            var jsonBody = JsonSerializer.Serialize(orderBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{PAYPAL_API}/v2/checkout/orders", content);

            string json = await response.Content.ReadAsStringAsync();

            // Ensure PayPal returns valid JSON to the frontend
            return Content(json, "application/json");
        }

        [HttpPost]
        public async Task<IActionResult> CapturePaypalOrder(string orderId)
        {
            if (string.IsNullOrEmpty(orderId))
                return BadRequest("Order ID missing");

            var token = await GetPaypalToken();
            var client = _clientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.PostAsync(
                $"{PAYPAL_API}/v2/checkout/orders/{orderId}/capture",
                new StringContent("{}", Encoding.UTF8, "application/json")
            );

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return BadRequest("PayPal capture failed:\n" + json);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("purchase_units", out var pu))
                return BadRequest("PayPal response missing purchase_units:\n" + json);

            decimal paidAmount = 0;
            var username = User.Identity!.Name;
            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return Unauthorized();
            try
            {
                if (pu[0].TryGetProperty("payments", out var payments) &&
                    payments.TryGetProperty("captures", out var captures))
                {
                    paidAmount = decimal.Parse(captures[0].GetProperty("amount").GetProperty("value").GetString()!);
                }
                else
                {
                    return BadRequest("PayPal response missing captures:\n" + json);
                }
            }
            catch
            {
                return BadRequest("Failed to read paid amount:\n" + json);
            }

            user.Balance += paidAmount;

            _context.BalanceTopups.Add(new BalanceTopup
            {
                UserId = user.Id,
                Amount = paidAmount,
                Currency = "USD",
                Provider = "PayPal",
                Reference = orderId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Successfully added ${paidAmount} to your balance!";
            return RedirectToAction("AddBalance");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateVnPayPayment(decimal amount)
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("Login");

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0";

            var model = new VnPaymentRequestModel
            {
                OrderId = int.TryParse(userId, out var id) ? id : 0,
                Amount = (double)amount,
                CreatedDate = DateTime.Now,
                Description = $"Topup wallet {userId}"
            };

            var paymentUrl = _vnPayService.CreatePaymentUrl(HttpContext, model);
            return Redirect(paymentUrl);
        }

        [HttpGet]
        public async Task<IActionResult> VNPayReturn()
        {
            var response = _vnPayService.PaymentExecute(Request.Query);

            if (!response.Success || response.VnPayResponseCode != "00")
            {
                TempData["Message"] = $"Payment failed: {response.VnPayResponseCode}";
                return RedirectToAction("AddBalance", "Account");
            }

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                if (long.TryParse(Request.Query["vnp_Amount"], out long amountVnd))
                {
                    decimal amountUsd = amountVnd / 100m / decimal.Parse(_config["VNPay:UsdToVnd"]);
                    var txnRef = Request.Query["vnp_TxnRef"].ToString();

                    user.Balance += amountUsd;

                    _context.BalanceTopups.Add(new BalanceTopup
                    {
                        UserId = user.Id,
                        Amount = amountUsd,
                        Currency = "USD",
                        Provider = "VNPay",
                        Reference = txnRef,
                        CreatedAt = DateTime.UtcNow
                    });

                    await _context.SaveChangesAsync();
                }
            }

            TempData["Message"] = "Payment successful!";
            return RedirectToAction("AddBalance", "Account");
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public IActionResult Manage(string search)
        {
            ViewBag.Search = search;

            var users = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                users = users.Where(u =>
                    u.Username.Contains(search) ||
                    u.Email.Contains(search) ||
                    u.Role.Contains(search)
                );
            }

            return View(users.ToList());
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public IActionResult Edit(int id)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            ViewBag.Roles = _context.Users
                .Select(u => u.Role)
                .Distinct()
                .ToList();

            return View(user);
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(User updatedUser)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == updatedUser.Id);
            if (user == null) return NotFound();

            user.Username = updatedUser.Username;
            user.Email = updatedUser.Email;
            user.Role = updatedUser.Role;
            user.Balance = updatedUser.Balance;

            if (!string.IsNullOrWhiteSpace(updatedUser.PasswordHash))
            {
                user.PasswordHash = HashPassword(updatedUser.PasswordHash);
            }

            _context.SaveChanges();
            return RedirectToAction("Manage");
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            _context.SaveChanges();
            return RedirectToAction("Manage");
        }

        [HttpGet]
        public async Task<IActionResult> VnPayDiagnostic(decimal amount = 1)
         {
             var vnp_Url = _config["VNPay:BaseUrl"];
             var tmnCode = _config["VNPay:TmnCode"];
             var secretKey = _config["VNPay:HashSecret"]?.Trim() ?? string.Empty;
             var returnUrl = _config["VNPay:ReturnUrl"];

             long amountVnd = (long)(amount * 23000) * 100;

             var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0";
             var txnRef = $"{userId}_{DateTime.UtcNow.Ticks}";

             var now = DateTime.UtcNow.AddHours(7);
             var createDate = now.ToString("yyyyMMddHHmmss");
             var expireDate = now.AddMinutes(15).ToString("yyyyMMddHHmmss");

             // produce two IP variants for testing
             var ipVariants = new[] { "127.0.0.1", "::1" };

             // produce two returnUrl variants (encoded and raw)
             var returnUrlEncoded = System.Net.WebUtility.UrlEncode(returnUrl).Replace("+", "%20");

             var sb = new StringBuilder();
             sb.AppendLine("VNPay diagnostic generated variants:");
             sb.AppendLine($"SecretKey (trimmed): '{secretKey}'");
             sb.AppendLine($"Base Url: {vnp_Url}");
             sb.AppendLine();

             var candidates = new List<string>();
             foreach (var ip in ipVariants)
             {
                 var vnpParams = new SortedList<string, string>(StringComparer.Ordinal)
                 {
                     { "vnp_Version", "2.1.0" },
                     { "vnp_Command", "pay" },
                     { "vnp_TmnCode", tmnCode },
                     { "vnp_Amount", amountVnd.ToString() },
                     { "vnp_CurrCode", "VND" },
                     { "vnp_TxnRef", txnRef },
                     { "vnp_OrderInfo", $"Topup wallet {txnRef}" },
                     { "vnp_OrderType", "other" },
                     { "vnp_Locale", "vn" },
                     { "vnp_ReturnUrl", returnUrl },
                     { "vnp_IpAddr", ip },
                     { "vnp_CreateDate", createDate },
                     { "vnp_ExpireDate", expireDate }
                 };

                 // encoded and non-encoded raw
                 var rawEncoded = VnPayHelper.BuildRawData(vnpParams);
                 var rawNoEncode = VnPayHelper.BuildRawDataWithoutEncoding(vnpParams);

                 // helper to compute HMAC with choice of key/input encoding and hex case
                 static string ComputeHmac(string secret, string input, Encoding keyEnc, Encoding inputEnc, bool upper)
                 {
                     var keyBytes = keyEnc.GetBytes(secret);
                     var inputBytes = inputEnc.GetBytes(input);
                     using var hmac = new HMACSHA512(keyBytes);
                     var hash = hmac.ComputeHash(inputBytes);
                     var hex = BitConverter.ToString(hash).Replace("-", "");
                     return upper ? hex.ToUpperInvariant() : hex.ToLowerInvariant();
                 }

                 // combinations to try
                 var keyEncodings = new[] { Encoding.UTF8, Encoding.ASCII };
                 var inputEncodings = new[] { Encoding.UTF8, Encoding.ASCII };
                 var hexCases = new[] { false, true }; // lower, upper
                 var rawVariants = new[] { new { Name = "encoded", Raw = rawEncoded }, new { Name = "no-encode", Raw = rawNoEncode } };
                 var includeHashTypeOptions = new[] { false, true };

                 sb.AppendLine($"--- IP: {ip} ---");
                 foreach (var rv in rawVariants)
                 {
                     sb.AppendLine($"Raw variant: {rv.Name}");
                     sb.AppendLine(rv.Raw);

                     foreach (var kEnc in keyEncodings)
                     foreach (var iEnc in inputEncodings)
                     foreach (var upper in hexCases)
                     foreach (var includeType in includeHashTypeOptions)
                     {
                         var hmac = ComputeHmac(secretKey, rv.Raw, kEnc, iEnc, upper);
                         var qs = VnPayHelper.BuildQueryString(vnpParams);
                         var fullUrl = $"{vnp_Url}?{qs}";

                         if (includeType) fullUrl += $"&vnp_SecureHashType=SHA512";
                         fullUrl += $"&vnp_SecureHash={hmac}";

                         candidates.Add(fullUrl);

                         sb.AppendLine($"keyEnc={kEnc.WebName}, inputEnc={iEnc.WebName}, hexUpper={upper}, includeType={includeType}");
                         sb.AppendLine($"HMAC: {hmac}");
                         sb.AppendLine($"URL: {fullUrl}");
                         sb.AppendLine();
                     }
                 }

                 // Also try variant where ReturnUrl is URL-encoded in params (to test mismatch)
                 var vnpParamsEncodedReturn = new SortedList<string, string>(vnpParams, StringComparer.Ordinal);
                 vnpParamsEncodedReturn["vnp_ReturnUrl"] = returnUrlEncoded;
                 var rawEncReturn = VnPayHelper.BuildRawData(vnpParamsEncodedReturn);
                 var h = ComputeHmac(secretKey, rawEncReturn, Encoding.UTF8, Encoding.UTF8, false);
                 var qs2 = VnPayHelper.BuildQueryString(vnpParamsEncodedReturn);
                 var url2 = $"{vnp_Url}?{qs2}&vnp_SecureHash={h}";
                 candidates.Add(url2);
                 sb.AppendLine("ReturnUrl encoded variant:");
                 sb.AppendLine(rawEncReturn);
                 sb.AppendLine($"HMAC: {h}");
                 sb.AppendLine($"URL: {url2}");
                 sb.AppendLine();
             }

             // If run=1 provided, perform HTTP GET for each candidate and collect results
             if (Request.Query.TryGetValue("run", out var runVal) && runVal == "1")
             {
                 var client = _clientFactory.CreateClient();
                 client.Timeout = TimeSpan.FromSeconds(15);
                 sb.AppendLine("\n--- Running candidates against VNPay ---\n");
                 foreach (var url in candidates)
                 {
                     sb.AppendLine($"Testing: {url}");
                     try
                     {
                         var resp = await client.GetAsync(url);
                         var body = await resp.Content.ReadAsStringAsync();
                         var snippet = body.Length > 2000 ? body.Substring(0, 2000) : body;
                         sb.AppendLine($"Status: {(int)resp.StatusCode} {resp.ReasonPhrase}");
                         sb.AppendLine("Body snippet:");
                         sb.AppendLine(snippet);

                        // Automated detection of VNPay payment page
                        var bodyLower = body.ToLowerInvariant();
                        var markers = new[] { "vnpay", "vpcpay", "paymentv2", "thanh toán", "<form", "vnp_amount", "vnp_txnref" };
                        if (markers.Any(m => bodyLower.Contains(m)))
                        {
                            sb.AppendLine("\n>>> AUTOMATIC MATCH: VNPay page likely detected for this candidate <<<\n");
                            // Return immediately with the diagnostic showing this successful candidate
                            sb.AppendLine("--- End run ---");
                            sb.AppendLine("--- End of diagnostics ---");
                            return Content(sb.ToString(), "text/plain");
                        }
                     }
                     catch (Exception ex)
                     {
                         sb.AppendLine($"Request failed: {ex.Message}");
                     }
                     sb.AppendLine();
                 }
                 sb.AppendLine("--- End run ---");
             }

             sb.AppendLine("--- End of diagnostics ---");
             return Content(sb.ToString(), "text/plain");
         }

        [Authorize]
        public IActionResult BalanceTopupHistory()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            IQueryable<BalanceTopup> query = _context.BalanceTopups
                .Include(x => x.User)
                .OrderByDescending(x => x.CreatedAt);

            if (role == "customer")
            {
                var topups = query
                    .Where(x => x.UserId == userId)
                    .OrderByDescending(x => x.CreatedAt)
                    .ToList();

                return View(topups);
            }
            return View(query.ToList());
        }

    }
}
