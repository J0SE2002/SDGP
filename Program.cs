using SDGP.Data;
using SDGP.Filters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Configurar sesión
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Registrar DatabaseContext
builder.Services.AddScoped<DatabaseContext>();

// Registrar filtros (SOLO los específicos, NO SessionFilter base)
builder.Services.AddScoped<AdminOnly>();
builder.Services.AddScoped<MedicoOnly>();
builder.Services.AddScoped<PacienteOnly>();
builder.Services.AddScoped<AuthenticatedOnly>();

// Registrar HttpContext
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// Usar sesión (IMPORTANTE: debe ir después de UseRouting y antes de UseEndpoints)
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();