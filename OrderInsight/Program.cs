using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using OrderInsight.Context;

// Not: Tarih ve sayı biçimleri (19 Ara 2026, 1.234,56 gibi) bilgisayarın dil ayarına göre değişiyordu.
// İngilizce Windows'ta farklı, Türkçe Windows'ta farklı görünmesin diye kültürü tr-TR olarak sabitledim.
var culture = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<OrderInsightContext>(options =>
{
    // Not: Toplu kayıt eklerken (ilk açılıştaki veri üretimi) EF her komuta daha fazla satır koysun diye
    // MaxBatchSize verdim. Varsayılan değerle yüz binlerce sipariş çok daha uzun sürüyordu.
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"), sql => sql.MaxBatchSize(200));
});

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

    context.Database.Migrate();
    SeedData.Initialize(context, app.Configuration, logger);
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

app.UseAuthorization();

// Not: Varsayılan sayfa Home/Index'ti ama orada boş bir "Welcome" sayfası vardı, direkt Dashboard açılsın diye değiştirdim.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
