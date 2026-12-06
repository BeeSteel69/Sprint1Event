using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.OpenApi.Models;
using Sprint1;
using System.Diagnostics;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<BookingProcessorOptions>()
    .BindConfiguration(BookingProcessorOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddControllers()
     .ConfigureApiBehaviorOptions(options =>
     {
         options.InvalidModelStateResponseFactory = context =>
         {
             var logger = context.HttpContext.RequestServices
                 .GetRequiredService<ILogger<Program>>();

             var errors = string.Join("; ", context.ModelState.Values
                 .SelectMany(v => v.Errors)
                 .Select(e => e.ErrorMessage));

             logger.LogWarning("Ошибка валидации для пути {Path}: {Errors}",
                 context.HttpContext.Request.Path, errors);

             // Возвращаем стандартный ProblemDetails
             var problemDetails = new ValidationProblemDetails(context.ModelState)
             {
                 Status = StatusCodes.Status400BadRequest,
                 Title = "Произошла одна или несколько ошибок валидации.",
                 Detail = errors,
                 Instance = context.HttpContext.Request.Path
             };

             return new BadRequestObjectResult(problemDetails);
         };
     });

// Состояние в памяти (Singleton)
builder.Services.AddSingleton<InMemoryStorage>();

// Репозитории и сервисы (единая стратегия Scoped)
builder.Services.AddScoped<IEventRepository, InMemoryEventRepository>();
builder.Services.AddScoped<IBookingRepository, InMemoryBookingRepository>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IBookingService, BookingService>();

// Фоновый обработчик
builder.Services.AddHostedService<BookingProcessorService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "My API",
        Version = "v1"
    });
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);
});

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        var statusCode = context.HttpContext.Response.StatusCode;
        context.ProblemDetails.Status ??= statusCode;
        context.ProblemDetails.Title ??= ReasonPhrases.GetReasonPhrase(statusCode);
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;

        // Гарантируем наличие traceId во всех ответах (и из middleware, и из роутинга)
        context.ProblemDetails.Extensions.TryAdd(
           "traceId",
           Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);

        // Если ответ пришёл без исключения (например, 404 от роутинга), заполняем Detail
        if (context.Exception is null && context.ProblemDetails.Detail is null && statusCode == 404)
        {
            context.ProblemDetails.Detail = "Маршрут или ресурс не найден.";
        }
    };
});

var app = builder.Build();

app.UseStatusCodePages();

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
    {
        options.SerializeAsV2 = true;
    });
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
    });
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();