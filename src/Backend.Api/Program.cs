
using Backend.Infrastructure.Persistence;
using Backend.Application.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Backend.Application.Services;
using Backend.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Backend.Application.Interfaces;
using Backend.Infrastructure.Repositories;
using Microsoft.AspNetCore.StaticFiles;
using Backend.Infrastructure.Email;
using Backend.Infrastructure.Payment.VnPay;
using Backend.Application.Mqtt;
using Backend.Application.Mqtt.Handlers;
using Backend.Infrastructure.Messaging.Mqtt;
using MQTTnet;
using MQTTnet.Extensions.ManagedClient;
using Backend.Infrastructure.Realtime.Hubs;
using Backend.Infrastructure.Realtime;
using Backend.Infrastructure.BackgroundJobs;
using System.Text.Json.Serialization;
using Backend.Api.Swagger;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Backend.Infrastructure.Notifications;

var builder = WebApplication.CreateBuilder(args);

var configuredFirebasePath = builder.Configuration["Firebase:ServiceAccountPath"];
var firebaseConfigPath = configuredFirebasePath
    ?? Path.Combine(AppContext.BaseDirectory, "firebase-service-account.json");

if (File.Exists(firebaseConfigPath))
{
    try
    {
        if (FirebaseApp.DefaultInstance == null)
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = CredentialFactory
                    .FromFile<ServiceAccountCredential>(firebaseConfigPath)
                    .ToGoogleCredential()
            });
            Console.WriteLine($"Firebase initialized using service account: {firebaseConfigPath}");
        }
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException(
            $"Failed to initialize FirebaseApp from '{firebaseConfigPath}'.",
            ex);
    }
}
else
{
    var message = $"Firebase service account file not found: {firebaseConfigPath}";
    if (!string.IsNullOrWhiteSpace(configuredFirebasePath))
    {
        throw new FileNotFoundException(message, firebaseConfigPath);
    }

    Console.WriteLine(message);
    Console.WriteLine("Push notifications are disabled because Firebase:ServiceAccountPath is not configured.");
}

builder.Services.Configure<MqttOptions>(builder.Configuration.GetSection("Mqtt"));

builder.Services.AddSignalR();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SchemaFilter<StringEnumSchemaFilter>();

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Nhập:{your JWT token}"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(
        builder.Configuration.GetConnectionString("Default"),
        b => b.MigrationsAssembly("Backend.Infrastructure")
    ));

builder.Services.AddCors(options =>
{
    options.AddPolicy("SignalRCors", policy =>
    {
        // React Native (Expo) chạy trên device/emulator không có fixed origin
        // nên cho phép tất cả origin trong môi trường development
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Bắt buộc cho SignalR
    });
});

// DI
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AdminUserService>();
builder.Services.AddScoped<StationService>();
builder.Services.AddScoped<ChargerService>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddScoped<TelemetryService>();
builder.Services.AddScoped<CommandService>();
builder.Services.AddScoped<ChargingSessionService>();
builder.Services.AddScoped<WalletService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<ChargerQrTokenService>();
builder.Services.AddScoped<ChargingStartGuardService>();
builder.Services.AddScoped<VehicleService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.Configure<Backend.Application.DTOs.Users.StationSuggestionOptions>(builder.Configuration.GetSection("StationSuggestion"));
builder.Services.AddScoped<IUserLocationService, UserLocationService>();
builder.Services.AddScoped<IStationSuggestionService, StationSuggestionService>();
builder.Services.AddScoped<LoyaltyService>();
builder.Services.AddScoped<AnalyticsService>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<ImageStorageService>();
builder.Services.AddSingleton<RawSignalSamplingService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IOtpRepository, OtpRepository>();
builder.Services.AddScoped<IStationRepository, StationRepository>();
builder.Services.AddScoped<IChargerRepository, ChargerRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IChargingSessionRepository, ChargingSessionRepository>();
builder.Services.AddScoped<IChargerCommandRepository, ChargerCommandRepository>();
builder.Services.AddScoped<IChargingTelemetryRepository, ChargingTelemetryRepository>();
builder.Services.AddScoped<IChargerHeartbeatRepository, ChargerHeartBeatRepository>();
builder.Services.AddScoped<IWalletRepository, WalletRepository>();
builder.Services.AddScoped<IPaymentTransactionRepository, PaymentTransactionRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IVehicleModelRepository, VehicleModelRepository>();
builder.Services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IUserLocationRepository, UserLocationRepository>();
builder.Services.AddScoped<IStationSuggestionLogRepository, StationSuggestionLogRepository>();
builder.Services.AddScoped<IUserNotificationPreferenceRepository, UserNotificationPreferenceRepository>();
builder.Services.AddScoped<ILoyaltyRepository, LoyaltyRepository>();
builder.Services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
builder.Services.AddScoped<IPricingRepository, PricingRepository>();
builder.Services.AddScoped<IPushNotificationService, FirebasePushNotificationService>();

builder.Services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IChargingHubContext, ChargingHubContext>();
builder.Services.AddScoped<IRealtimeNotifier, RealtimeNotifier>();

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

builder.Services.Configure<VnPayConfig>(builder.Configuration.GetSection("VnPay"));
builder.Services.AddScoped<IVnPayService, VnPayService>();

builder.Services.Configure<GoogleAuthOptions>(builder.Configuration.GetSection("Authentication:Google"));


// MQTT client singleton
builder.Services.AddSingleton<IManagedMqttClient>(_ => new MqttFactory().CreateManagedMqttClient());

// Worker + publisher
builder.Services.AddSingleton<IMqttPublisher, MqttPublisher>();
builder.Services.AddHostedService<MqttWorker>();
builder.Services.AddHostedService<BookingTimeoutWorker>(); // Booking timeout check mỗi 30s
builder.Services.AddHostedService<ChargerOfflineWorker>(); // Charger offline check mỗi 1 phút
builder.Services.AddHostedService<RawSignalCleanupWorker>(); // Raw heartbeat/telemetry retention cleanup
builder.Services.AddHostedService<ScheduledNotificationWorker>(); // Scheduled notification delivery

// Dispatcher + handlers
builder.Services.AddScoped<IMqttMessageDispatcher, MqttMessageDispatcher>();
builder.Services.AddScoped<IHeartbeatHandler, HeartbeatHandler>();
builder.Services.AddScoped<ITelemetryHandler, TelemetryHandler>();
builder.Services.AddScoped<IAckHandler, AckHandler>();
builder.Services.AddScoped<IQrTokenRequestHandler, QrTokenRequestHandler>();
builder.Services.AddScoped<IRealtimeNotifier, RealtimeNotifier>();


// JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };

        // SignalR (WebSocket/SSE) không gửi Authorization header,
        // token được gửi qua query string: ?access_token=<jwt>
        opt.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });


builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Seed default admin user if none exists
await DbInitializer.SeedDefaultAdminAsync(app.Services);

app.UseMiddleware<ExceptionMiddleware>();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Smart Charging API v1"));
}

app.UseStaticFiles(new StaticFileOptions
{
    ServeUnknownFileTypes = true,
    DefaultContentType = "application/octet-stream"
});
app.UseWebSockets();
app.UseCors("SignalRCors");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChargingHub>("/hubs/charging");

app.Run();
