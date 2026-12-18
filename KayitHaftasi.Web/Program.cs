var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews().AddJsonOptions(ayarlar =>
{
    ayarlar.JsonSerializerOptions.Converters.Add(new KayitHaftasi.Web.Models.KesinUzunSayiDonusturucu());
});
builder.Services.AddScoped<KayitHaftasi.Web.Services.WebSimulasyonServisi>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Yerel HTTP ile demo yapılabilir; üretimde HTTPS yönlendirmesi korunur.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
