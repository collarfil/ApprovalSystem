using System.Text;
using ApprovalSystem.Application;
using ApprovalSystem.Application.Common;
using ApprovalSystem.Application.Interfaces;
using ApprovalSystem.Application.Services;
using ApprovalSystem.Core.Interfaces;
using ApprovalSystem.Infrastructure;
using ApprovalSystem.Infrastructure.Repositories;
using ApprovalSystem.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ApprovalSystem.Api.Middleware;
using ApprovalSystem.Api.Security;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Approval Engine API",
        Version = "v2",
        Description =
            "Multi-level approval engine for Finance, HR, Medical, Purchase and any other department.\n\n" +
            "**Rules the engine enforces**\n" +
            "- The approver is always the authenticated user (JWT). Body fields such as `approverId` are ignored.\n" +
            "- Nobody can approve, reject, escalate or return their own request, and a requester is never assigned to it.\n" +
            "- Levels run strictly in order; only the assignee of the current level can act.\n" +
            "- A user who approved one level of a request is never assigned another level of it (four-eyes).\n" +
            "- Every write is one transaction guarded by PostgreSQL `xmin` optimistic concurrency. " +
            "Send the `rowVersion` you last read; a stale or concurrent write returns **409 Conflict**.\n\n" +
            "**Errors** are `application/problem+json` with `status`, `title`, `detail` and `message`: " +
            "401 bad credentials or token, 403 not allowed, 404 not found, 409 concurrency conflict, " +
            "422 business rule violated, 400 validation failed.\n\n" +
            "**Authorize**: call `POST /api/Auth/login`, then click *Authorize* and paste the `token` (without the word Bearer)."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT returned by POST /api/Auth/login."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    foreach (var xml in new[] { "ApprovalSystem.Api.xml", "ApprovalSystem.Application.xml" })
    {
        var path = Path.Combine(AppContext.BaseDirectory, xml);
        if (File.Exists(path))
            c.IncludeXmlComments(path, includeControllerXmlComments: true);
    }

    c.CustomSchemaIds(t => t.FullName!.Replace("ApprovalSystem.Application.DTOs.", string.Empty).Replace("+", "."));
});

// CORS --- UPDATED TO ALLOW LOCALHOST AND ALL VERCEL SUBDOMAINS ---
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactPolicy", policy =>
    {
        policy
            .SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrWhiteSpace(origin)) return false;
                var uri = new Uri(origin);
                return uri.Host == "localhost" 
                    || uri.Host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase);
            })
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Application & Infrastructure Layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddScoped<IRequestService, RequestService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IApprovalService, ApprovalService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IFileUploadService, FileUploadService>();
builder.Services.AddScoped<IWorkflowDefinitionService, WorkflowDefinitionService>();
builder.Services.AddScoped<IWorkflowEngine, WorkflowEngine>();
builder.Services.AddScoped<IWorkflowRuleService, WorkflowRuleService>();
builder.Services.AddScoped<IWorkflowStepDefinitionService, WorkflowStepDefinitionService>();
builder.Services.AddScoped<IReportService, ReportService>();

// Repositories
builder.Services.AddScoped<IRequestRepository, RequestRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IWorkflowDefinitionRepository, WorkflowDefinitionRepository>();
builder.Services.AddScoped<IWorkflowStepDefinitionRepository, WorkflowStepDefinitionRepository>();
builder.Services.AddScoped<IWorkflowRuleRepository, WorkflowRuleRepository>();
builder.Services.AddScoped<IApprovalStepRepository, ApprovalStepRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IFileUploadRepository, FileUploadRepository>();

// JWT Configuration
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,

            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    builder.Configuration["JwtSettings:SecretKey"]!)),

            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.Admin, policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(ctx => AdminRules.IsAdmin(ctx.User, builder.Configuration)));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICallerAccessor, HttpCallerAccessor>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Schema only: `dotnet run -- --migrate-only` applies pending EF migrations and exits.
// No dotnet-ef tool needed.
if (args.Contains("--migrate-only"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApprovalSystem.Infrastructure.Persistence.ApprovalDbContext>();
    await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.MigrateAsync(db.Database);
    app.Logger.LogInformation("Migrations applied.");
    return;
}

// Demo data: `dotnet run -- --seed` (or --seed-only to exit afterwards), or Seed:Enabled=true.
// Applies pending migrations, then seeds only if the demo admin does not exist yet.
if (args.Contains("--seed") || args.Contains("--seed-only") || app.Configuration.GetValue<bool>("Seed:Enabled"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider
        .GetRequiredService<ApprovalSystem.Infrastructure.Persistence.Seeding.DatabaseSeeder>()
        .SeedAsync();

    if (args.Contains("--seed-only"))
        return;
}

// Maps domain exceptions to 401/403/404/409/422 problem responses.
app.UseExceptionHandler();
// Empty 401/403/404 responses (e.g. from authorization policies) get a ProblemDetails body too.
app.UseStatusCodePages();

// Swagger UI and the OpenAPI document: always on in Development; elsewhere only when
// Swagger:Enabled = true (env var Swagger__Enabled=true). Off by default in production.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Approval Engine API v2");
        c.DisplayRequestDuration();
        c.RoutePrefix = "swagger";
    });
}

app.UseRouting();
app.UseCors("ReactPolicy");
app.UseAuthentication();
app.UseAuthorization();

// Health check endpoint for UptimeRobot (₦0 keep-alive)
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }));

app.MapControllers();

app.Run();

/// <summary>Entry point; public for integration tests.</summary>
public partial class Program { }
