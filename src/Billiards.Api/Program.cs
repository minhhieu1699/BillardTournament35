using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Billiards.Application;
using Billiards.Domain;
using Billiards.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Billiards Tournament API", Version = "v1" });
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { { scheme, Array.Empty<string>() } });
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Thiếu Jwt:Key.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key phải dài ít nhất 32 byte.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };
    });
builder.Services.AddAuthorization();

var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:4200"];
builder.Services.AddCors(options => options.AddPolicy("web", policy =>
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var (status, title) = error switch
    {
        AppException appError => (appError.StatusCode, appError.Message),
        DbUpdateException => (409, "Dữ liệu bị trùng hoặc không còn hợp lệ."),
        _ => (500, "Có lỗi hệ thống.")
    };
    if (status == 500)
        app.Logger.LogError(error, "Unhandled exception");
    context.Response.StatusCode = status;
    context.Response.ContentType = "application/problem+json";
    await context.Response.WriteAsJsonAsync(new { title, status });
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BilliardsDbContext>();
    db.Database.Migrate();
    await DbInitializer.SeedRanksAsync(db);
    var bands = db.ScoreRanks.Select(x => new ScoreRankBand(x.Code, x.MinRating, x.SortOrder)).ToList();
    var seeds = db.RankLevels.ToDictionary(x => x.Code, x => x.SeedRating);
    var ratedPlayers = db.RatingChanges.Select(c => c.PlayerId).Distinct().ToHashSet();
    foreach (var player in db.Players.ToList())
    {
        if (ratedPlayers.Contains(player.Id))
        {
            player.ScoreRank = RatingPolicy.RankOf(player.Rating, bands);
            continue;
        }
        if (player.RatingSeed != 0 && !(player.Rating == 600m && player.RankLevel != RankLevels.Beginner))
        {
            player.ScoreRank = RatingPolicy.RankOf(player.Rating, bands);
            continue;
        }
        player.RatingSeed = seeds.GetValueOrDefault(player.RankLevel, RatingPolicy.SeedFromRankLevel(player.RankLevel));
        player.Rating = player.RatingSeed;
        player.ScoreRank = RatingPolicy.RankOf(player.Rating, bands);
    }
    db.SaveChanges();
    var passwords = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    if (app.Environment.IsDevelopment())
        await DbInitializer.SeedAsync(db, passwords, seedDemoUsers: true);
    else
    {
        await DbInitializer.SeedAsync(db, passwords, seedDemoUsers: false);
        var email = app.Configuration["Admin:Email"];
        var password = app.Configuration["Admin:Password"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
            await DbInitializer.SeedAdminAsync(db, passwords, email, password);
    }

    var matches = scope.ServiceProvider.GetRequiredService<MatchService>();
    await matches.RebuildRatingsAsync(CancellationToken.None);
}

app.UseCors("web");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
var spaIndex = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
if (File.Exists(spaIndex))
    app.MapFallbackToFile("index.html");
app.Run();

public class JwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration) => _configuration = configuration;

    public string Create(LoginResult user)
    {
        var minutes = int.TryParse(_configuration["Jwt:ExpiresMinutes"], out var value) ? value : 720;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString())
        };
        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    public Guid? UserId =>
        Guid.TryParse(_accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
