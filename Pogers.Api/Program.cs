using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using Pogers.Core.Services;
using Pogers.Core.WorkItems;
using Pogers.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Die Api liest nur, Import und Migration macht der Worker
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddAbfragen();

builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// "Ja" statt 0, fuer die Antworten und fuer Swagger
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// Fehler immer als ProblemDetails-JSON statt HTML-Seite
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/personen", async (
    string? fraktion, IPersonQueryService abfrage, CancellationToken ct, int wahlperiode = 21) =>
    TypedResults.Ok(await abfrage.GetPersonenAsync(wahlperiode, fraktion, ct)));

// TypedResults, damit Swagger die Antworttypen kennt
app.MapGet("/api/personen/{id:int}", async Task<Results<Ok<PersonDetail>, NotFound>> (
    int id, IPersonQueryService abfrage, CancellationToken ct, int wahlperiode = 21) =>
    await abfrage.GetPersonAsync(id, wahlperiode, ct) is { } person ? TypedResults.Ok(person) : TypedResults.NotFound());

app.MapGet("/api/personen/{id:int}/stimmen", async Task<Results<Ok<IReadOnlyList<PersonStimmeItem>>, NotFound>> (
    int id, IAbstimmungQueryService abfrage, CancellationToken ct, int wahlperiode = 21) =>
    await abfrage.GetStimmenVonPersonAsync(id, wahlperiode, ct) is { } stimmen ? TypedResults.Ok(stimmen) : TypedResults.NotFound());

app.MapGet("/api/fraktionen", async (IPersonQueryService abfrage, CancellationToken ct, int wahlperiode = 21) =>
    TypedResults.Ok(await abfrage.GetFraktionenAsync(wahlperiode, ct)));

app.MapGet("/api/status", async (IStatusQueryService abfrage, CancellationToken ct, int wahlperiode = 21) =>
    TypedResults.Ok(await abfrage.GetDatenstandAsync(wahlperiode, ct)));

app.MapGet("/api/abstimmungen", async (IAbstimmungQueryService abfrage, CancellationToken ct, int wahlperiode = 21) =>
    TypedResults.Ok(await abfrage.GetAbstimmungenAsync(wahlperiode, ct)));

app.MapGet("/api/abstimmungen/{id:int}", async Task<Results<Ok<AbstimmungDetail>, NotFound>> (
    int id, IAbstimmungQueryService abfrage, CancellationToken ct) =>
    await abfrage.GetAbstimmungAsync(id, ct) is { } abstimmung ? TypedResults.Ok(abstimmung) : TypedResults.NotFound());

app.Run();
