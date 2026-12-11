using System.Text.Json;
using System.Text.Json.Serialization;
using API.Middlewares;
using Application;
using Infrastructure;
using Infrastructure.Context;
using Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var _builder = WebApplication.CreateBuilder(args);
var _congig = _builder.Services.AddSingleton<IConfiguration>(_builder.Configuration);

var adminEmail = _builder.Configuration["SeedData:AdminEmail"] ?? "admin@rentacar.com";


// --- 1. SERVIS KAYITLARI (DEPENDENCY INJECTION) ---
_builder.Services.AddHttpContextAccessor();
_builder.Services.AddApplication();
_builder.Services.AddInfrastructure(_builder.Configuration);
_builder.Services.AddExceptionHandler<API.Exceptions.ExceptionHandler>().AddProblemDetails();
_builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
      options.JsonSerializerOptions.Converters.Add(new TurkeyDateTimeOffsetConverter());
    });
// _builder.Services.AddControllers().AddOData(_opt => { _opt.Select().Filter().Count().Expand().OrderBy().SetMaxTop(100); });
_builder.Services.AddEndpointsApiExplorer();
_builder.Services.AddSwaggerGen(c =>
{
  // 🚗 Standart REST ve MediatR operasyonları için bir doküman tanımı
  c.SwaggerDoc("v1-All", new OpenApiInfo { Title = "RentCar API - All Endpoints", Version = "v1"});
  c.SwaggerDoc("v1-Branches", new() { Title = "RentCar Branches", Version = "v1" });
  c.SwaggerDoc("v1-Categories", new() { Title = "RentCar Categories", Version = "v1" });
  c.SwaggerDoc("v1-Auth", new() { Title = "RentCar Auth", Version = "v1" });
  c.SwaggerDoc("v1-Users", new() { Title = "RentCar Users", Version = "v1" });
  c.SwaggerDoc("v1-Profiles", new() { Title = "RentCar Profiles", Version = "v1" });
  c.SwaggerDoc("v1-Roles", new() { Title = "RentCar Roles", Version = "v1" });
  c.SwaggerDoc("v1-Permissions", new() { Title = "RentCar Permissions", Version = "v1" });
  c.SwaggerDoc("v1-ProtectionPackages", new() { Title = "RentCar ProtectionPackages", Version = "v1" });
  c.SwaggerDoc("v1-BenefitCategories", new() { Title = "RentCar BenefitCategories", Version = "v1" });
  c.SwaggerDoc("v1-Extras", new() { Title = "RentCar Extras", Version = "v1" });
  c.SwaggerDoc("v1-Vehicles", new() { Title = "RentCar Vehicles", Version = "v1" });
  c.SwaggerDoc("v1-VehicleModels", new() { Title = "RentCar VehicleModels", Version = "v1" });
  c.SwaggerDoc("v1-VehicleTypes", new() { Title = "RentCar VehicleTypes", Version = "v1" });
  c.SwaggerDoc("v1-VehicleImages", new() { Title = "RentCar VehicleImages", Version = "v1" });
  c.SwaggerDoc("v1-Customers-Auth", new() { Title = "RentCar Customers-Auth", Version = "v1" });
  c.SwaggerDoc("v1-Customers-Profile", new() { Title = "RentCar Customers-Profile", Version = "v1" });
  c.SwaggerDoc("v1-Customers-Management", new() { Title = "RentCar Customers-Management", Version = "v1" });
  c.SwaggerDoc("v1-Reservations", new() { Title = "RentCar Reservations", Version = "v1" });
  c.SwaggerDoc("v1-Rentals", new() { Title = "RentCar Rentals", Version = "v1" });
  c.SwaggerDoc("v1-Dashboards", new() { Title = "RentCar Dashboards", Version = "v1" });
  c.SwaggerDoc("v1-Inspections", new() { Title = "RentCar Inspections", Version = "v1" });

  // Endpoint'leri GroupName'e göre doğru sekmeye dağıtan sihirli kural kanka!
  c.DocInclusionPredicate((docName, apiDesc) =>
  {
    // ALL dokümanı tüm endpointleri içerir
    if (docName == "v1-All")
      return true;

    // Diğer dokümanlar sadece kendi GroupName'lerini içerir
    return apiDesc.GroupName == docName;
  });

  // JWT Authentication Tanımlaması
  c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
  {
    In = ParameterLocation.Header,
    Description = "Please enter token",
    Name = "Authorization",
    Type = SecuritySchemeType.Http,
    BearerFormat = "JWT",
    Scheme = "Bearer"
  });

  c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
  {
    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
  });
});

_builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowAngularApp", policy =>
  {
    policy.WithOrigins("http://localhost:4200", "https://localhost:4200")
          .AllowAnyMethod()
          .AllowAnyHeader()
          .AllowCredentials()
          .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
  });
});

_builder.Services.AddResponseCompression(opt =>
{
  opt.EnableForHttps = true;
});

// API Katmanındaki Zamanlayıcıyı Kaydet
_builder.Services.AddHostedService<API.BackgroundJobs.BackgroundJobScheduler>();

_builder.Services.AddTransient<SecurityStampMiddleware>();
//==========================================================================================>
// --- 2. MIDDLEWARE BORU HATTI (PIPELINE) SIRALAMASI ---
var app = _builder.Build();

// 1. EN DIŞ KALE: Hataları küresel yakalama
app.UseExceptionHandler();

// 2. GÜVENLİK PROTOKOLÜ: HTTPS Yönlendirmesi
app.UseHttpsRedirection();

// wwwroot klasörünü dış dünyaya açar
app.UseStaticFiles();

// 3. PERFORMANS KATMANI: Giden veriyi sıkıştırma
app.UseResponseCompression();


//===================================================================>
// 4. GELİŞTİRİCİ ARAÇLARI: Swagger Paneli
if (app.Environment.IsDevelopment())
{
  app.UseSwagger();
  app.UseSwaggerUI(c =>
  {
    c.SwaggerEndpoint("/swagger/v1-All/swagger.json", "RentCar API (All)");
    c.SwaggerEndpoint("/swagger/v1-Branches/swagger.json", "RentCar Branches");
    c.SwaggerEndpoint("/swagger/v1-Categories/swagger.json", "RentCar Categories");
    c.SwaggerEndpoint("/swagger/v1-Auth/swagger.json", "RentCar Auth");
    c.SwaggerEndpoint("/swagger/v1-Users/swagger.json", "RentCar Users");
    c.SwaggerEndpoint("/swagger/v1-Profiles/swagger.json", "RentCar Profiles");
    c.SwaggerEndpoint("/swagger/v1-Roles/swagger.json", "RentCar Roles");
    c.SwaggerEndpoint("/swagger/v1-Permissions/swagger.json", "RentCar Permissions");
    c.SwaggerEndpoint("/swagger/v1-ProtectionPackages/swagger.json", "RentCar ProtectionPackages");
    c.SwaggerEndpoint("/swagger/v1-BenefitCategories/swagger.json", "RentCar BenefitCategories");
    c.SwaggerEndpoint("/swagger/v1-Extras/swagger.json", "RentCar Extras");
    c.SwaggerEndpoint("/swagger/v1-Vehicles/swagger.json", "RentCar Vehicles");
    c.SwaggerEndpoint("/swagger/v1-VehicleModels/swagger.json", "RentCar VehicleModels");
    c.SwaggerEndpoint("/swagger/v1-VehicleTypes/swagger.json", "RentCar VehicleTypes");
    c.SwaggerEndpoint("/swagger/v1-VehicleImages/swagger.json", "RentCar VehicleImages");
    c.SwaggerEndpoint("/swagger/v1-Customers-Auth/swagger.json", "RentCar Customers-Auth");
    c.SwaggerEndpoint("/swagger/v1-Customers-Profile/swagger.json", "RentCar Customers-Profile");
    c.SwaggerEndpoint("/swagger/v1-Customers-Management/swagger.json", "RentCar Customers-Management");
    c.SwaggerEndpoint("/swagger/v1-Reservations/swagger.json", "RentCar Reservations");
    c.SwaggerEndpoint("/swagger/v1-Rentals/swagger.json", "RentCar Rentals");
    c.SwaggerEndpoint("/swagger/v1-Dashboards/swagger.json", "RentCar Dashboards");
    c.SwaggerEndpoint("/swagger/v1-Inspections/swagger.json", "RentCar Inspections");


  });
}

// 5. ADRESLEME KATMANI
app.UseRouting();

// 6. DIŞ DÜNYA İZNİ: CORS politikası
app.UseCors("AllowAngularApp");

// 7. HIZ SINIRLAYICI (Rate Limiter): Yetkilendirmeden ÖNCE çalışarak API'yi korur kanks
app.UseRateLimiter();

// 8. KİMLİK DOĞRULAMA (Authentication)
app.UseAuthentication();

// 9. GÜVENLİK DAMGASI (Custom Middleware)
app.UseMiddleware<SecurityStampMiddleware>();

// 10. YETKİ KONTROLÜ (Authorization)
app.UseAuthorization();

// 11. ENDPOINT MAPPING
app.MapControllers().RequireAuthorization();
// =====================================================================================
// 👑 VERITABANI DATA SEED İŞLEMLERİ (MANTIKSAL SIRALAMA)
// =====================================================================================
// 👑 VERITABANI DATA SEED İŞLEMLERİ
using (var scope = app.Services.CreateScope())
{
  var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
  var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

  try
  {
    await context.Database.MigrateAsync();
    await app.InitializeDatabaseSeedAsync(config);
  }
  catch (Exception ex)
  {
    // Uygulamanın loglama servisini (ILogger) kullanarak hatayı yazdır
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "Veritabanı migration veya seed işlemi sırasında hata oluştu.");
    // Gerekirse uygulamayı durdur veya hata ile devam et
    throw;
  }
}
// =====================================================================================

// 12. MOTORU ÇALIŞTIR
await app.RunAsync();


/*
  NOT: Bu converter, API'den dönen tüm DateTimeOffset değerlerini 
  Türkiye saatine (UTC+3) çevirerek serileştirir.
  
  Neden? Çünkü .NET varsayılan olarak DateTimeOffset'ları UTC (+00:00) olarak döndürür.
  Bu da frontend'de ve Postman'de tarihlerin Türkiye saatinden 3 saat geride görünmesine neden olur.
   
  Bu converter sayesinde:
  - API yanıtlarında tarihler "2026-12-03T02:15:37.527+03:00" gibi görünür.
  - Veritabanındaki (DBeaver) tarihlerle birebir uyumlu olur.
  - Frontend'de ekstra dönüşüm yapmaya gerek kalmaz.
  
  Kullanım: Program.cs'de AddControllers().AddJsonOptions(...) içine eklenir.

*/
public class TurkeyDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
  private static readonly TimeZoneInfo TurkeyTimeZone =
      TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"); // Linux/Mac için
                                                              // Windows için: "Turkey Standard Time"

  public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return DateTimeOffset.Parse(reader.GetString()!);
  }

  public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
  {
    var turkeyTime = TimeZoneInfo.ConvertTime(value, TurkeyTimeZone);
    writer.WriteStringValue(turkeyTime.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz"));
  }
}