using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth.Claims;

using Microsoft.EntityFrameworkCore;
using web_robotics.Data;

namespace web_robotics
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var adminPort = builder.Configuration.GetValue<int?>("AdminPortal:Port") ?? 5192;
            builder.Services.AddControllersWithViews();
            builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddSingleton<web_robotics.Services.MagazinePdf>();
            builder.Services.AddSingleton<Services.ReviewListUpdates>();
            var connection = builder.Configuration.GetConnectionString("MySqlDatabase");
            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException("Configure ConnectionStrings:MySqlDatabase in User Secrets or environment variables.");
            builder.Services.AddDbContext<AdminAccountDbContext>(options => options.UseMySQL(connection));
            builder.Services.Configure<PasswordHasherOptions>(options =>
            {
                options.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
                options.IterationCount = 220_000;
            });
            builder.Services.AddScoped<IPasswordHasher<AdminAccount>, PasswordHasher<AdminAccount>>();
            builder.Services.AddMemoryCache();
            builder.Services.AddSingleton<Services.PasswordResetLinks>();
            builder.Services.AddSingleton<Services.AccountMail>();
            builder.Services.AddHostedService(sp => sp.GetRequiredService<Services.AccountMail>());
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("password-recovery", context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        (context.Request.RouteValues["action"], context.Connection.RemoteIpAddress), _ =>
                            new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(10) }));
                options.AddPolicy("lab-contact", context =>
                    RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress,
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 3, Window = TimeSpan.FromMinutes(10) }));
                options.OnRejected = async (rejection, ct) =>
                    await rejection.HttpContext.Response.WriteAsync("Bạn đã thử quá nhiều lần. Vui lòng thử lại sau ít phút.", ct);
            });
            builder.Services.AddDbContext<MySqlRoboticsDbContext>(options => options.UseMySQL(connection),
                optionsLifetime: ServiceLifetime.Singleton);
            if (builder.Configuration.GetValue<bool>("Chatbot:Enabled"))
            {
                builder.Services.AddSingleton<Services.ChatCatalogRepairs>();
                builder.Services.AddSingleton<Services.ChatCatalogMonitor>();
                builder.Services.AddHostedService(sp => sp.GetRequiredService<Services.ChatCatalogMonitor>());
            }
            builder.Services.AddScoped<RoboticsDbContext>(services =>
            {
                var db = services.GetRequiredService<MySqlRoboticsDbContext>();
                services.GetService<Services.ChatCatalogMonitor>()?.Observe(db);
                return db;
            });
            builder.Services.AddSingleton<Services.SiteSettingsService>();
            builder.Services.AddScoped<Services.RoboticsDataService>();
            builder.Services.AddScoped<Services.RoboticsChatKnowledge>();
            builder.Services.AddScoped<Services.ChatTopicFilter>();
            builder.Services.AddScoped<Services.RoboticsAssistantService>();
            builder.Services.AddSingleton<Services.IEnglishTranslator, Services.HunyuanTranslator>();
            builder.Services.AddSingleton<Services.TranslationStore>();
            builder.Services.AddSingleton<Services.TranslationService>();
            builder.Services.AddSingleton<Services.TranslationWarmup>();
            builder.Services.AddHostedService(sp => sp.GetRequiredService<Services.TranslationWarmup>());
            builder.Services.AddHttpClient<Services.GeminiChatClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5)
                });
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("translation", context => RateLimitPartition.GetConcurrencyLimiter(
                    "local-model", _ => new ConcurrencyLimiterOptions { PermitLimit = 5, QueueLimit = 0 }));
                options.AddPolicy("chat", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
            });
            var authentication = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.CookieManager = new PortalCookieManager();
                    options.LoginPath = "/tai-khoan/dang-nhap";
                    options.AccessDeniedPath = "/tai-khoan/tu-choi";
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.Events.OnValidatePrincipal = async context =>
                    {
                        var principal = context.Principal;
                        var store = context.HttpContext.RequestServices.GetRequiredService<AdminAccountDbContext>();
                        var account = int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                            ? await store.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, context.HttpContext.RequestAborted)
                            : null;
                        if (account is not { Enabled: true } || !principal!.IsInRole(account.Role) ||
                            principal.FindFirstValue(AdminAccess.Claim) != account.ContentPermissions.ToString() ||
                            (principal.FindFirstValue(AdminAccess.PasswordVersionClaim) ?? "0") != account.PasswordVersion.ToString())
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    };
                });
            var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
            var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
            if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
            {
                authentication.AddGoogle(options =>
                {
                    options.ClientId = googleClientId;
                    options.ClientSecret = googleClientSecret;
                    options.CallbackPath = "/tai-khoan/signin-google";
                    options.ClaimActions.MapJsonKey("google:email_verified", "email_verified");
                    options.Events.OnTicketReceived = Services.GoogleAccountSignIn.CompleteAsync;
                    options.Events.OnRemoteFailure = context =>
                    {
                        context.Response.Redirect("/tai-khoan/dang-nhap?googleError=true");
                        context.HandleResponse();
                        return Task.CompletedTask;
                    };
                });
            }
            builder.Services.AddAuthorization();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                DatabaseInitializer.Initialize(scope.ServiceProvider.GetRequiredService<RoboticsDbContext>());
                var accounts = scope.ServiceProvider.GetRequiredService<AdminAccountDbContext>();

                using var setup = accounts.Database.BeginTransaction();
                if (!accounts.Accounts.Any())
                {
                    var username = (builder.Configuration["AdminAuth:Username"] ?? "admin").Trim();
                    var password = builder.Configuration["AdminAuth:Password"];
                    if (username.Length is > 0 and <= 80 && password is { Length: >= 6 and <= 128 })
                    {
                        var firstAdmin = new AdminAccount
                        {
                            Username = username,
                            NormalizedUsername = AdminAccount.Normalize(username),
                            Role = AdminAccount.Administrator
                        };
                        firstAdmin.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminAccount>>()
                            .HashPassword(firstAdmin, password);
                        accounts.Accounts.Add(firstAdmin);
                        accounts.SaveChanges();
                    }
                    else
                    {
                        app.Logger.LogWarning("No administrator account exists. Configure AdminAuth:Username and AdminAuth:Password (6–128 characters) to create the first account.");
                    }
                }
                setup.Commit();
            }



            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            if (!app.Environment.IsDevelopment())
                app.UseWhen(ctx => ctx.Connection.LocalPort != adminPort, branch => branch.UseHttpsRedirection());
            // Compress public assets only. Personalized pages and chat streams
            // should never pass through the compression middleware.
            app.UseWhen(context =>
                context.Request.Path.StartsWithSegments("/css") ||
                context.Request.Path.StartsWithSegments("/js") ||
                context.Request.Path.StartsWithSegments("/lib") ||
                context.Request.Path.StartsWithSegments("/i18n"), assets =>
            {
                assets.UseResponseCompression();
                assets.UseStaticFiles(new StaticFileOptions
                {
                    OnPrepareResponse = ctx =>
                    {
                        if (ctx.Context.Request.Query["v"].ToString().Length == 43)
                            ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                    }
                });
                assets.Run(context =>
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return Task.CompletedTask;
                });
            });
            app.UseStaticFiles();
            app.UseRouting();
            app.UseRateLimiter();

            app.Use(async (context, next) =>
            {
                var path = context.Request.Path;
                if (context.Connection.LocalPort == adminPort && path.StartsWithSegments("/tai-khoan/signin-google"))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                await next();
            });
            app.UseAuthentication();
            app.Use(async (context, next) =>
            {
                var path = context.Request.Path;
                var controller = context.Request.RouteValues["controller"] as string;
                var action = context.Request.RouteValues["action"] as string;
                if (context.Connection.LocalPort == adminPort)
                {
                    if (HttpMethods.IsGet(context.Request.Method) && path == "/quan-tri-noi-bo/nguoi-dung")
                    {
                        var publicUrl = app.Configuration["AdminPortal:PublicUrl"] ?? "http://localhost:5191";
                        context.Response.Redirect(publicUrl.TrimEnd('/') + "/tai-khoan/nguoi-dung");
                        return;
                    }
                    if (path == "/" || path == "/quan-tri-noi-bo/dang-nhap")
                    {
                        context.Response.Redirect("/quan-tri-noi-bo");
                        return;
                    }
                    var accountRecoveryAction = controller == "Account" && action is "Login" or "Logout" or "AccessDenied";
                    var adminAccountAction = accountRecoveryAction || (controller == "Account" && action is "ChangePassword" or "EditProfile" or "ProfileAvatar" or "ShareKnowledge");
                    if (!adminAccountAction && controller is not ("Admin" or "AdminAccounts" or "AdminSite" or "AdminMagazines"))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }
                    if (!accountRecoveryAction && context.User.Identity?.IsAuthenticated == true && !context.User.IsInRole(AdminAccount.Administrator))
                    {
                        if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                            context.Response.Redirect("/tai-khoan/tu-choi");
                        else
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return;
                    }
                }
                else if (controller is "Admin" or "AdminAccounts" or "AdminSite" or "AdminMagazines")
                {
                    var communityAction = action is "Index" or "SaveArticle" or "UploadImages" or "ImportWord" or "RenderPreviewBody";
                    var editorAction = controller is "Admin" or "AdminMagazines" && context.User.IsInRole(AdminAccount.Editor);
                    if (!editorAction && !(controller == "Admin" && context.User.IsInRole(AdminAccount.User) && communityAction))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        return;
                    }
                }
                await next();
            });
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
