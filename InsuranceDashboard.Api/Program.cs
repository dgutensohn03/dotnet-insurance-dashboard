using InsuranceDashboard.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using InsuranceDashboard.Api.Validation;
using InsuranceDashboard.Api.Repositories;
using InsuranceDashboard.Shared.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins("http://localhost:5198", "https://localhost:7198").AllowAnyHeader().AllowAnyMethod()));
var connectionString = builder.Configuration.GetConnectionString("Insurance") ?? new SqliteConnectionStringBuilder { DataSource = Path.Combine(builder.Environment.ContentRootPath, "insureops.db"), ForeignKeys = true }.ToString();
builder.Services.AddDbContext<InsuranceDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IPolicyRepository, PolicyRepository>();
builder.Services.AddScoped<IClaimsRepository, ClaimsRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<InsuranceDbContext>().Database.MigrateAsync();
app.UseCors();
app.Use(async (context,next) =>
{
    try { await next(context); }
    catch (DomainConflictException error) when (!context.Response.HasStarted)
    { await Results.Conflict(new { error = error.Message }).ExecuteAsync(context); }
    catch (DbUpdateConcurrencyException) when (!context.Response.HasStarted)
    { await Results.Conflict(new { error = "The record was changed concurrently. Reload and retry." }).ExecuteAsync(context); }
    catch (DbUpdateException error) when (!context.Response.HasStarted && error.InnerException is SqliteException { SqliteErrorCode: 19 })
    { await Results.Conflict(new { error = "A record conflicts with a database constraint." }).ExecuteAsync(context); }
});
app.MapGet("/api/health", async (InsuranceDbContext db) => await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503));

app.MapGet("/api/policies", async (IPolicyRepository repository) => Results.Ok(await repository.GetAllAsync()));
app.MapGet("/api/policies/{id:int}", async (int id, IPolicyRepository repository) => { var item = await repository.GetByIdAsync(id); return item is null ? Results.NotFound() : Results.Ok(item); });
app.MapPut("/api/policies/{id:int}", async (int id, Policy policy, IPolicyRepository repository) => { var errors = DomainValidation.Policy(policy); if (errors.Count > 0) return Results.ValidationProblem(errors); var updated = await repository.UpdateAsync(id, policy); return updated is null ? Results.NotFound() : Results.Ok(updated); });

app.MapGet("/api/claims", async (IClaimsRepository repository) => Results.Ok(await repository.GetAllAsync()));
app.MapGet("/api/claims/{id:int}", async (int id, IClaimsRepository repository) => { var item = await repository.GetByIdAsync(id); return item is null ? Results.NotFound() : Results.Ok(item); });
app.MapPost("/api/claims", async (Claim claim, IClaimsRepository repository) => { var errors = DomainValidation.Claim(claim); if (errors.Count > 0) return Results.ValidationProblem(errors); var created = await repository.AddAsync(claim); return Results.Created($"/api/claims/{created.Id}", created); });
app.MapPut("/api/claims/{id:int}", async (int id, Claim claim, IClaimsRepository repository) => { var errors = DomainValidation.Claim(claim); if (errors.Count > 0) return Results.ValidationProblem(errors); var updated = await repository.UpdateAsync(id, claim); return updated is null ? Results.NotFound() : Results.Ok(updated); });
app.MapPost("/api/claims/{id:int}/archive", async (int id, long revision, IClaimsRepository repository) => { var item = await repository.ArchiveAsync(id, revision); return item is null ? Results.NotFound() : Results.Ok(item); });
app.MapPost("/api/claims/{id:int}/restore", async (int id, long revision, IClaimsRepository repository) => { var item = await repository.RestoreAsync(id, revision); return item is null ? Results.NotFound() : Results.Ok(item); });

app.MapGet("/api/customers", async (ICustomerRepository repository) => Results.Ok(await repository.GetAllAsync()));
app.MapGet("/api/customers/{id:int}", async (int id, ICustomerRepository repository) => { var item = await repository.GetByIdAsync(id); return item is null ? Results.NotFound() : Results.Ok(item); });
app.MapPost("/api/customers", async (Customer customer, ICustomerRepository repository) => { var errors = DomainValidation.Customer(customer); if (errors.Count > 0) return Results.ValidationProblem(errors); var created = await repository.AddAsync(customer); return Results.Created($"/api/customers/{created.Id}", created); });
app.MapPut("/api/customers/{id:int}", async (int id, Customer customer, ICustomerRepository repository) => { var errors = DomainValidation.Customer(customer); if (errors.Count > 0) return Results.ValidationProblem(errors); var updated = await repository.UpdateAsync(id, customer); return updated is null ? Results.NotFound() : Results.Ok(updated); });
app.MapPost("/api/customers/{id:int}/archive", async (int id, long revision, ICustomerRepository repository) => { var item = await repository.ArchiveAsync(id, revision); return item is null ? Results.NotFound() : Results.Ok(item); });
app.MapPost("/api/customers/{id:int}/restore", async (int id, long revision, ICustomerRepository repository) => { var item = await repository.RestoreAsync(id, revision); return item is null ? Results.NotFound() : Results.Ok(item); });

app.MapGet("/api/history/{entityType}/{id:int}", async (string entityType,int id,InsuranceDbContext db,HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var exists = entityType switch
    {
        "Claim" => await db.Claims.AnyAsync(x=>x.Id==id),
        "Customer" => await db.Customers.AnyAsync(x=>x.Id==id),
        "Policy" => await db.Policies.AnyAsync(x=>x.Id==id),
        _ => false
    };
    if (!exists) return Results.NotFound();
    var entries = await db.AuditEvents.AsNoTracking()
        .Where(x=>x.EntityType==entityType && x.EntityId==id)
        .OrderByDescending(x=>x.Revision).Take(30)
        .Select(x=>new RecordHistoryEntry(x.Revision,x.Action,x.ChangedFields,x.OccurredAt)).ToListAsync();
    return Results.Ok(new RecordHistory(false,entries));
});

app.MapGet("/api/summary", async (IPolicyRepository policyRepository, IClaimsRepository claimsRepository) =>
{
    var policies = await policyRepository.GetAllAsync(); var claims = (await claimsRepository.GetAllAsync()).Where(c => !c.IsArchived).ToList();
    var writtenPremium = policies.Where(p => p.Active).Sum(p => p.Premium) * 12m;
    var incurredLosses = claims.Sum(c => c.Amount);
    var summary = new DashboardSummary(
        policies.Count(p => p.Active),
        claims.Count(c => c.Status is "Open" or "Investigating"),
        writtenPremium,
        claims.Where(c => c.Status != "Closed").Sum(c => c.Amount),
        writtenPremium == 0 ? 0 : incurredLosses / writtenPremium);
    return Results.Ok(summary);
});
app.Run();
