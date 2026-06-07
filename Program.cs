using SimuladorTrafico.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Singleton: el estado de la simulación vive en memoria
// mientras la app esté corriendo
builder.Services.AddSingleton<TraficoService>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Trafico}/{action=Index}/{id?}");

app.Run();