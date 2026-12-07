using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Application.Abstractions.Security;
using ECommerceSystem.Application.Abstractions.Services;
using ECommerceSystem.Application.Services;
using ECommerceSystem.Infrastructure.Persistence;
using ECommerceSystem.Infrastructure.Repositories;
using ECommerceSystem.Infrastructure.Security;
using ECommerceSystem.Web.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
var connectionString = builder.Configuration.GetConnectionString("EcsDatabase");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("請先執行 Initialize-Database.ps1 或設定 ConnectionStrings:EcsDatabase。");

builder.Services.AddScoped<IDbConnectionFactory>(_ => new DbConnectionFactory(connectionString));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IStoreRepository, StoreRepository>();
builder.Services.AddScoped<IStoreImageRepository, StoreImageRepository>();
builder.Services.AddScoped<MyStoreService>();
builder.Services.AddScoped<IListingRepository, ListingRepository>();
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ICommerceRepository, CommerceRepository>();
builder.Services.AddScoped<CommerceService>();
builder.Services.AddScoped<IListingImageRepository, ListingImageRepository>();
builder.Services.AddScoped<ListingImageService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IAccountAuthenticationService, AccountAuthenticationService>();
builder.Services.AddScoped<AccountRegistrationService>();
builder.Services.AddSingleton<IPasswordVerifier, BCryptPasswordVerifier>();
builder.Services.AddScoped<AccountCookieEvents>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/AccessDenied";
        options.EventsType = typeof(AccountCookieEvents);
        options.Cookie.Name = "ECommerceSystem.Auth";
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    })
    .AddJwtBearer("PartnerBearer", options =>
    {
        // Authority 是 TokenDemo 的網址，ECS 用它取得發行者資訊和公開驗簽金鑰。
        options.Authority = builder.Configuration["PartnerOrders:Authority"];
        options.Audience = "orders-api";
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidTypes = ["at+jwt", "application/at+jwt"];
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy("OrdersRead", policy =>
    {
        // 這個 Policy 指定用廠商的 Bearer Token 驗證。
        policy.AddAuthenticationSchemes("PartnerBearer");
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context => context.User.FindAll("scope")
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains("orders.read", StringComparer.Ordinal));
    });
});

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.Run();






