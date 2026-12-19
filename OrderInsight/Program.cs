using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using OrderInsight.Context;
using OrderInsight.Entities;
using OrderInsight.Services;

// Not: Tarih ve sayı biçimleri (19 Ara 2026, 1.234,56 gibi) bilgisayarın dil ayarına göre değişiyordu.
// İngilizce Windows'ta farklı, Türkçe Windows'ta farklı görünmesin diye kültürü tr-TR olarak sabitledim.
var culture = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Not: Panelde giriş kontrolü yoktu, adresi bilen herkes bütün sayfalara girebiliyordu.
    // [Authorize]'ı controller'lara tek tek yazmak yerine filtre olarak ekledim; böylece yeni bir controller eklendiğinde
    // unutulup açıkta kalma ihtimali yok. Giriş ve kayıt sayfaları [AllowAnonymous] ile bu kuralın dışında tutuluyor.
    var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.Filters.Add(new AuthorizeFilter(policy));

    // Not: Veri değiştiren bütün isteklerde (POST) sahte istek (CSRF) belirteci kontrol ediliyor.
    // Formlardaki gizli __RequestVerificationToken alanını Razor'ın form tag helper'ı kendisi ekliyor.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddDbContext<OrderInsightContext>(options =>
{
    // Not: Toplu kayıt eklerken (ilk açılıştaki veri üretimi) EF her komuta daha fazla satır koysun diye
    // MaxBatchSize verdim. Varsayılan değerle yüz binlerce sipariş çok daha uzun sürüyordu.
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"), sql =>
    {
        sql.MaxBatchSize(200);

        // Not: Varsayılan sorgu süresi 30 saniye. Uygulama yeni açıldığında veritabanının belleği boş olduğu için
        // ilk ağır sorgular yavaş bir diskte bu süreyi aşıp hata verebiliyordu. Süreyi 2 dakikaya çıkardım;
        // sayfa geç açılsa bile hata vermesinden iyidir.
        sql.CommandTimeout(120);
    });
});

// Not: Kullanıcı ve rol yönetimi için ASP.NET Core Identity. Şifreler veritabanında açık değil, özet (hash) olarak tutuluyor.
builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    // Not: Mail sunucusu ayarlıysa kullanıcı e-postasını doğrulamadan giriş yapamıyor.
    // Ayarlı değilse doğrulama maili gönderilemeyeceği için bu şartı aramıyorum (yoksa kimse giriş yapamazdı).
    options.SignIn.RequireConfirmedEmail = !string.IsNullOrWhiteSpace(builder.Configuration["MailSettings:Host"]);
    options.Password.RequiredLength = 8;

    // 5 hatalı denemeden sonra hesap 5 dakika kilitlensin (şifre deneme saldırılarına karşı)
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<OrderInsightContext>()
.AddDefaultTokenProviders() // şifre sıfırlama ve e-posta doğrulama bağlantılarındaki tek kullanımlık kodları üretir
.AddErrorDescriber<TurkishIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(options =>
{
    // Giriş yapmamış biri bir sayfayı açmaya çalışırsa buraya yönlendiriliyor
    options.LoginPath = "/Login/Index";
    // Giriş yapmış ama yetkisi olmayan biri (ör. İzleyici silmeye çalışırsa) buraya yönlendiriliyor
    options.AccessDeniedPath = "/Login/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// Not: Bazı istatistik sorguları yüz binlerce satırı grupluyor. Sonuçları kısa süreliğine bellekte tutmak için (IMemoryCache).
builder.Services.AddMemoryCache();

builder.Services.AddScoped<OpenAIService>();
builder.Services.AddScoped<MailService>();

// Not: MLContext'i her istekte yeniden oluşturmak yerine DI'dan alıyorum (Forecast ve Loyalty controller'ları kullanıyor).
builder.Services.AddScoped<MLContext>();
builder.Services.AddHttpClient();

var app = builder.Build();

// Not: Uygulama ayağa kalkarken veritabanı yoksa oluşturuluyor (Migrate), tablolar boşsa örnek veri üretiliyor.
// Böylece projeyi indiren biri hiçbir script çalıştırmadan direkt F5'e basıp dashboard'u dolu görebiliyor.
// Veri zaten varsa sadece son siparişten bugüne kadar olan boşluk tamamlanıyor (SeedData.Initialize içinde).
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<OrderInsightContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    // Migration'lardan biri mevcut yüz binlerce siparişi güncelliyor, varsayılan 30 saniyelik süre yetmeyebilir
    context.Database.SetCommandTimeout(300);
    context.Database.Migrate();
    SeedData.Initialize(context, app.Configuration, logger);

    // Not: Roller veritabanında yoksa oluşturuluyor. Rol sistemi sonradan eklendiği için, daha önce oluşturulmuş
    // ve henüz rolü olmayan kullanıcıları da Yönetici yapıyorum (yoksa güncellemeden sonra kimse hiçbir şey yapamazdı).
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

    foreach (var roleName in AppRoles.All)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
            await roleManager.CreateAsync(new AppRole { Name = roleName });
    }

    foreach (var user in userManager.Users.ToList())
    {
        if ((await userManager.GetRolesAsync(user)).Count == 0)
        {
            await userManager.AddToRoleAsync(user, AppRoles.Admin);

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await userManager.UpdateAsync(user);
            }
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Sıra önemli: önce kimlik doğrulanır (kim olduğu), sonra yetki kontrol edilir (girebilir mi)
app.UseAuthentication();
app.UseAuthorization();

// Not: Varsayılan sayfa Home/Index'ti ama orada boş bir "Welcome" sayfası vardı, direkt Dashboard açılsın diye değiştirdim.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
