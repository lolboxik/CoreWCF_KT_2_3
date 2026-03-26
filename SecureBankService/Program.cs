using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SecureBankService.Behaviors;
using SecureBankService.Contracts;
using SecureBankService.Models;
using SecureBankService.Services;
using System.Security.Claims;
using System.Text;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var key = Encoding.UTF8.GetBytes(jwtSettings["Secret"] ?? "YourSuperSecretKeyHereMinimum32CharactersLong!");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseInMemoryDatabase("BankDb"));

builder.Services.AddIdentity<ApplicationUser, AppRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var token = context.Request.Headers["Authorization"]
                .FirstOrDefault()?.Split(" ").Last();

            if (!string.IsNullOrEmpty(token))
                context.Token = token;

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ClientOnly", policy =>
        policy.RequireRole("Client"));
    options.AddPolicy("OperatorOrAdmin", policy =>
        policy.RequireRole("Operator", "Administrator"));
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Administrator"));
});

builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<BankService>();
builder.Services.AddSingleton<ServiceAuthorizationBehavior>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Secure Bank Service", Version = "v1" });
});

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app.Services);

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<BankService>();

    var httpsBinding = new BasicHttpBinding(BasicHttpSecurityMode.Transport);

    serviceBuilder.AddServiceEndpoint<BankService, IBankService>(
        httpsBinding,
        "/BankService/secure");

    var metadataBehavior = app.Services.GetRequiredService<CoreWCF.Description.ServiceMetadataBehavior>();
    metadataBehavior.HttpsGetEnabled = true;
    metadataBehavior.HttpsGetUrl = new Uri("https://localhost:5001/BankService/metadata");
});

app.MapPost("/api/auth/login", async (LoginModel model, UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager, IConfiguration config) =>
{
    var user = await userManager.FindByNameAsync(model.Username);
    if (user == null)
        return Results.Unauthorized();

    var result = await signInManager.CheckPasswordSignInAsync(user, model.Password, false);
    if (!result.Succeeded)
        return Results.Unauthorized();

    var jwtSettings = config.GetSection("JwtSettings");
    var key = Encoding.UTF8.GetBytes(jwtSettings["Secret"] ?? "YourSuperSecretKeyHereMinimum32CharactersLong!");

    var roles = await userManager.GetRolesAsync(user);
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.UserName!),
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim("FullName", user.FullName)
    };

    foreach (var role in roles)
    {
        claims.Add(new Claim(ClaimTypes.Role, role));
    }

    var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(claims),
        Expires = DateTime.UtcNow.AddHours(2),
        Issuer = jwtSettings["Issuer"],
        Audience = jwtSettings["Audience"],
        SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
    };

    var token = tokenHandler.CreateToken(tokenDescriptor);

    return Results.Ok(new { Token = tokenHandler.WriteToken(token) });
});

app.UseSwagger();
app.UseSwaggerUI();

app.Run();

public class LoginModel
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
}
