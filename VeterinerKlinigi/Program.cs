using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Services;

// Ondalık sayılar her bilgisayarda "4.5" şeklinde okunsun
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity: rol desteği açık, e-posta onayı zorunlu değil
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
        options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<TurkceIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Giriş yapmamış kullanıcı ve yetkisiz erişim bizim sayfalarımıza yönlensin.
// /api isteklerinde ise sayfaya yönlendirmek yerine 401 / 403 dönsün.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP: istemciler çerez kullanamadığı için token (Bearer) ile giriş yapar.
// Token'ı /api/token adresinden e-posta + şifre ile alır.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// MCP: /mcp adresine sadece geçerli token'ı olan kullanıcılar erişebilir
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPolitikasi", policy =>
    {
        policy.AddAuthenticationSchemes(IdentityConstants.BearerScheme);
        policy.RequireAuthenticatedUser();
    });
});

// MVC + API. Durum alanı JSON'da sayı yerine "Bekliyor" gibi yazı olarak görünsün
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Ortak iş kuralları: MVC, REST API ve MCP aynı servisi kullanır
builder.Services.AddScoped<IRandevuService, RandevuService>();

// MCP: araçlar isteği yapan kullanıcıyı HttpContext'ten okur
builder.Services.AddHttpContextAccessor();

// MCP sunucusu: HTTP üzerinden, her istek bağımsız (stateless)
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<KlinikMcpAraclari>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP: /mcp adresi, token zorunlu
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

// Uygulama açılırken: migration'ları uygula, rolleri, admin hesabını ve örnek verileri oluştur
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

app.Run();