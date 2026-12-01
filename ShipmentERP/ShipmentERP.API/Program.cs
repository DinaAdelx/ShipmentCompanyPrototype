using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ShipmentERP.API.Hubs;
using ShipmentERP.API.Middleware;
using ShipmentERP.API.Services;
using ShipmentERP.Application;
using ShipmentERP.Application.Common;
using ShipmentERP.Infrastructure;
using ShipmentERP.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IRealtimeNotificationService, SignalRNotificationService>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});
builder.Services.AddSignalR();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.SetIsOriginAllowed(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.Host == "localhost")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? Environment.GetEnvironmentVariable("JWT_KEY")
    ?? throw new InvalidOperationException("Jwt:Key is not configured. Set Jwt:Key in appsettings.Development.json, User Secrets, or JWT_KEY environment variable.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "ShipmentERP",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "ShipmentERP.Frontend",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("SalesAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Sales.Manage")));
    options.AddPolicy("OperationsAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Operations.Manage")));
    options.AddPolicy("WarehouseAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Warehouse.Manage")));
    options.AddPolicy("ProcurementAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Procurement.Manage")));
    options.AddPolicy("FinanceAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Finance.Manage")));
    options.AddPolicy("HrAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "HR.Manage")));
    options.AddPolicy("HrOrOpsDriversAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "HR.Manage") || c.User.HasClaim("permission", "Operations.Manage")));
    options.AddPolicy("ApprovalsViewAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Approvals.Decide") || c.User.HasClaim("permission", "Sales.Manage") || c.User.HasClaim("permission", "Procurement.Manage")));
    options.AddPolicy("ApprovalAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Approvals.Decide")));
    options.AddPolicy("ExecutiveDashboardAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || (c.User.HasClaim("permission", "Dashboard.View") && c.User.HasClaim("permission", "Approvals.Decide"))));
    options.AddPolicy("OperationsDashboardAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Operations.Manage")));
    options.AddPolicy("FinanceDashboardAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Finance.Manage")));
    options.AddPolicy("VendorDashboardAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Procurement.Manage")));
    options.AddPolicy("AdminAccess", p => p.RequireAssertion(c =>
        c.User.IsInRole("Admin") || c.User.HasClaim("permission", "Admin.Manage")));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "GlobalTrans ShipmentERP API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapFallbackToFile("index.html").AllowAnonymous();

// Apply migrations / ensure DB and seed sample data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShipmentErpDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    if (db.Database.IsSqlServer())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }
    if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
    {
        await SeedData.InitializeAsync(db, hasher);
    }
}

app.Run();

public partial class Program { }
