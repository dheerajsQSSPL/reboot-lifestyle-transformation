using REBOOT.Infrastructure;
using REBOOT.Application.Authentication;
using REBOOT.Application.Assessments;
using REBOOT.Application.Challenges;
using REBOOT.Application.Tracking;
using REBOOT.Application.Analytics;
using REBOOT.Application.Coach;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "REBOOT API",
        Version = "v1",
        Description = "Backend foundation for the REBOOT lifestyle program."
    });

    var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<LifestyleAssessmentService>();
builder.Services.AddScoped<ChallengeService>();
builder.Services.AddScoped<DailyTrackingService>();
builder.Services.AddScoped<AnalyticsService>();
builder.Services.AddScoped<LifestyleCoachService>();
builder.Services.AddScoped<ICoachContextPreparer, CoachContextPreparer>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("Coach", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddSingleton<IChallengeTaskGenerator, ChallengeTaskGenerator>();
builder.Services.AddSingleton(TimeProvider.System);

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
    options.AddPolicy("AuthCookies", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
var appServiceEnforcesHttps = app.Environment.IsProduction()
    && builder.Configuration.GetValue<bool>("Hosting:AppServiceEnforcesHttps");

if (appServiceEnforcesHttps)
{
    // App Service HTTPS Only redirects public HTTP and terminates public TLS.
    // No client-supplied forwarded header is needed or trusted here.
    app.Use((context, next) =>
    {
        context.Request.Scheme = Uri.UriSchemeHttps;
        return next(context);
    });
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler();
    app.UseHsts();
}

if (!appServiceEnforcesHttps)
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapFallback("{*path:nonfile}", async context =>
{
    if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
    var indexPath = Path.Combine(webRoot, "index.html");
    if (!File.Exists(indexPath))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "text/html";
    await context.Response.SendFileAsync(indexPath, context.RequestAborted);
});

app.Run();

public partial class Program { }
