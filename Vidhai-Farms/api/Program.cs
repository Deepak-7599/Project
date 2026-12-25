using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VidhaiFarms.Api;

var builder = WebApplication.CreateBuilder(args);
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key must be configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "VidhaiFarms";

builder.Services.AddDbContext<FarmsDb>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<EnquiryMailer>();

var app = builder.Build();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<FarmsDb>();
    await database.Database.EnsureCreatedAsync();
}

app.MapPost("/api/auth/login", (LoginRequest request, IConfiguration configuration) =>
{
    if (request.Email != configuration["Admin:Email"] ||
        request.Password != configuration["Admin:Password"])
        return (IResult)Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.Name, request.Email),
        new Claim(ClaimTypes.Role, "Admin")
    };
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(jwtIssuer, claims: claims,
        expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
});

app.MapGet("/api/products", async (FarmsDb db) =>
    Results.Ok(await db.Products.OrderBy(product => product.Id).ToListAsync()));
app.MapGet("/api/products/{id:int}", async (int id, FarmsDb db) =>
{
    var product = await db.Products.FindAsync(id);
    if (product is null) return (IResult)Results.NotFound();
    return Results.Ok(product);
});
app.MapPost("/api/products", async (ProductRequest request, FarmsDb db) =>
{
    if (!ValidProduct(request))
        return (IResult)Results.BadRequest(new { message = "Enter a type, non-negative price, specification, and valid image URL." });

    var product = new Product
    {
        Type = request.Type.Trim(),
        Price = request.Price,
        Specification = request.Specification.Trim(),
        ImageUrl = request.ImageUrl.Trim()
    };
    db.Products.Add(product);
    await db.SaveChangesAsync();
    return Results.Created($"/api/products/{product.Id}", product);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));
app.MapPut("/api/products/{id:int}", async (int id, ProductRequest request, FarmsDb db) =>
{
    if (!ValidProduct(request))
        return (IResult)Results.BadRequest(new { message = "Enter a type, non-negative price, specification, and valid image URL." });
    var product = await db.Products.FindAsync(id);
    if (product is null) return (IResult)Results.NotFound();

    product.Type = request.Type.Trim();
    product.Price = request.Price;
    product.Specification = request.Specification.Trim();
    product.ImageUrl = request.ImageUrl.Trim();
    await db.SaveChangesAsync();
    return Results.Ok(product);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));
app.MapDelete("/api/products/{id:int}", async (int id, FarmsDb db) =>
{
    var product = await db.Products.FindAsync(id);
    if (product is null) return (IResult)Results.NotFound();
    db.Products.Remove(product);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapPost("/api/enquiries", async (
    EnquiryRequest request, FarmsDb db, EnquiryMailer mailer, ILogger<Enquiry> logger) =>
{
    if (string.IsNullOrWhiteSpace(request.CompanyName) ||
        !MailAddress.TryCreate(request.Email, out _) ||
        string.IsNullOrWhiteSpace(request.Mobile) ||
        string.IsNullOrWhiteSpace(request.Message) ||
        request.CompanyName.Length > 200 || request.Email.Length > 320 ||
        request.Mobile.Length > 40 || request.Message.Length > 4000)
        return (IResult)Results.BadRequest(new { message = "Enter a valid company, email, mobile, and message." });

    var product = await db.Products.FindAsync(request.ProductId);
    if (product is null) return (IResult)Results.BadRequest(new { message = "The selected product does not exist." });

    var enquiry = new Enquiry
    {
        ProductId = product.Id,
        ProductType = product.Type,
        CompanyName = request.CompanyName.Trim(),
        Email = request.Email.Trim(),
        Mobile = request.Mobile.Trim(),
        Message = request.Message.Trim(),
        CreatedAt = DateTime.UtcNow
    };
    db.Enquiries.Add(enquiry);
    await db.SaveChangesAsync();
    try
    {
        await mailer.SendAsync(enquiry);
    }
    catch (Exception exception) when (exception is SmtpException or InvalidOperationException or FormatException or ArgumentException)
    {
        logger.LogError(exception, "Enquiry {EnquiryId} was saved but could not be emailed.", enquiry.Id);
        return (IResult)Results.Problem(
            "Your enquiry was saved, but email delivery failed. Please contact Vidhai Farms.",
            statusCode: StatusCodes.Status502BadGateway);
    }
    return Results.Created($"/api/enquiries/{enquiry.Id}", new { enquiry.Id });
});
app.MapGet("/api/enquiries", async (FarmsDb db) =>
    Results.Ok(await db.Enquiries.OrderByDescending(enquiry => enquiry.CreatedAt).ToListAsync()))
    .RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run("http://localhost:5050");

static bool ValidProduct(ProductRequest request) =>
    !string.IsNullOrWhiteSpace(request.Type) && request.Type.Length <= 120 &&
    request.Price >= 0 &&
    !string.IsNullOrWhiteSpace(request.Specification) && request.Specification.Length <= 2000 &&
    Uri.TryCreate(request.ImageUrl, UriKind.Absolute, out var imageUri) &&
    (imageUri.Scheme == Uri.UriSchemeHttp || imageUri.Scheme == Uri.UriSchemeHttps);

