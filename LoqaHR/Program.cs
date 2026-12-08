
using LoqaHRAPI.BackgroundJobs;
using CorePush.Google;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Identity;
using LoqaHR.Dtos;
using LoqaHRAPI.Extensions;
using LoqaHRAPI.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

/*builder.WebHost.UseUrls("http://*:44317;http://*:5001")
                    .UseContentRoot(Directory.GetCurrentDirectory())
                    .UseIISIntegration();*/

ConfigurationManager configuration = builder.Configuration;

//Log
//LogManager.LoadConfiguration(string.Concat(Directory.GetCurrentDirectory(), "/nlog.config"));

// Add authentication with Microsoft identity platform
builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme).AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));
builder.Services.Configure<AzureAdOptions>(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddSingleton<Microsoft.Extensions.Logging.ILogger>(sp => sp.GetRequiredService<ILoggerFactory>().CreateLogger("Default"));

builder.Services.Configure<FcmSettings>(builder.Configuration.GetSection("FcmSettings"));

builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.ConfigureCors();
builder.Services.ConfigureFCM(configuration);
builder.Services.ConfigureTwilio(configuration);
builder.Services.ConfigureIISIntegration();
builder.Services.ConfigureLoggerService();
builder.Services.ConfigureMSSqlContext(builder.Configuration);
//builder.Services.ConfigureMySqlContext(builder.Configuration);
builder.Services.ConfigureIdentity();
builder.Services.ConfigureSignalR();
builder.Services.ConfigureRepository();
builder.Services.AddBackgroundJobs(builder.Configuration);   // queue + workers + recurring jobs (BackgroundJobs/)
//builder.Services.AddAutoMapper(typeof(MappingProfile));


// files folder: OUTSIDE wwwroot (configurable with "Recruitment:FilesFolder")


//JWT
// Adding Authentication

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.SaveToken = true;
        options.RequireHttpsMetadata = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidAudience = configuration["JWT:ValidAudience"],
            ValidIssuer = configuration["JWT:ValidIssuer"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(configuration["JWT:Secret"]!))
        };
    })
    .AddScheme<
        Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, CandidateAuthenticationHandler>(CandidateAuthenticationHandler.SchemeName,
            options => { });

builder.Services.AddAuthorization();



builder.Services.AddControllers().AddJsonOptions(opt =>
{

    var enumConverter = new JsonStringEnumConverter();
    opt.JsonSerializerOptions.Converters.Add(enumConverter);

});

builder.Services.AddControllersWithViews()
                .AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Self Service API",
        Version = "v1",
        Description = "Self Service API with JWT Authentication",
        Contact = new OpenApiContact { Name = "Support", Email = "support@company.com" }
    });

    // Type = Http => المستخدم يلصق التوكن فقط بدون كتابة "Bearer "
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Paste your JWT token only (without 'Bearer ').",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});



var app = builder.Build();

app.UseResponseCompression();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSwagger();
app.UseSwaggerUI();
app.ConfigureCustomExceptionMiddleware();

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.All
});



app.UseCors(x => x
                 .AllowAnyMethod()
                 .AllowAnyOrigin()
                 .AllowAnyHeader()
                 .SetIsOriginAllowed(origin => true));

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/Chat");

try
{
    using var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    context.Database.Migrate();
}
catch (Exception ex)
{
    var logger = app.Services
        .GetRequiredService<ILogger<Program>>();

    logger.LogError(ex, "Database migration failed");

    logger.LogError("Exception: {Message}", ex.Message);
    logger.LogError("Inner Exception: {InnerException}",
        ex.InnerException?.ToString());

    throw;
}
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
    var roles = new[] { "superadmin", "admin", "accounts", "manager", "hr", "user", "PublicRelations", "ITSupport", "recruiter" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new AppRole
            {
                Name = role
            });
        }
    }
}
app.Run();
