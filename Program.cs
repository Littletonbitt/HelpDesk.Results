using HelpDesk.Results.Models;
using HelpDesk.Results.Services;
using HelpDesk.Results.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ITicketRepository, InMemoryTicketRepository>();

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();
app.MapOpenApi();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
        options.SwaggerEndpoint("/openapi/v1.json", "HelpDesk.Results_v1.0.0");
});


if (app.Environment.IsDevelopment())
{
	app.UseDeveloperExceptionPage();
}
else
{
	app.UseExceptionHandler("/error/exception");
}

app.UseStatusCodePagesWithReExecute("/error/status/{0}");
app.UseStaticFiles();


app.MapGet("/", () =>
{
	var html = @"
    	<!DOCTYPE html>
    	<html>
    		<head><meta charset='utf-8'><title>HelpDesk.Results</title></head>
    		<body>
        		<h1>HelpDesk.Results - демонстрация Results API</h1>
        		<ul>
           			<li><a href='/about/text'>/about/text</a> - Results.Text</li>
           			<li><a href='/about/content'>/about/content</a> - Results.Content</li>
            			<li><a href='/api/tickets'>/api/tickets</a> - список заявок (JSON)</li>
            			<li><a href='/api/tickets/1'>/api/tickets/1</a> - заявка #1</li>
            			<li><a href='/api/tickets/create?title=Тест&priority=2'>/api/tickets/create?title=Тест&priority=2</a> - создание</li>
            			<li><a href='/api/tickets/create?priority=2'>/api/tickets/create?priority=2</a> - ошибка (нет title)</li>
            			<li><a href='/api/tickets/999'>/api/tickets/999</a> - 404 NotFound</li>
            			<li><a href='/status/unauthorized'>/status/unauthorized</a> - 401</li>
            			<li><a href='/status/forbidden'>/status/forbidden</a> - 403</li>
            			<li><a href='/status/custom/418'>/status/custom/418</a> - 418 I'm a teapot</li>
            			<li><a href='/redirect/old-tickets'>/redirect/old-tickets</a> – LocalRedirect -> /api/tickets</li>
            			<li><a href='/redirect/ticket/1'>/redirect/ticket/1</a> - RedirectToRoute -> ticket-details</li>
            			<li><a href='/files/readme'>/files/readme</a> - скачать readme.txt</li>
            			<li><a href='/throw'>/throw</a> - генерация исключения</li>
            			<li><a href='/unknown'>/unknown</a> - 404 (обрабатывается StatusCodePages)</li>
        		</ul>
    		</body>
  	</html>";
    	return Results.Extensions.Html(html);
});

app.MapGet("/about/text", () => Results.Text("Hello from Results.Text!"));

app.MapGet("/about/content", () => Results.Content(
			content: "Привет из Results.Content (UTF-16)",
			contentType: "text/plain; charset=utf-16",
			contentEncoding: Encoding.Unicode
			)
);

app.MapGet("/api/tickets", (ITicketRepository repo) => Results.Ok(repo.GetAll()));

app.MapGet("/api/tickets/{id:int}", (int id, ITicketRepository repo) =>
{
	var ticket = repo.GetById(id);
	return ticket is null
        	? Results.NotFound(new { message = $"Заявка с id {id} не найдена" })
        	: Results.Ok(ticket);
}).WithName("ticket-details");

app.MapGet("/api/tickets/create", (string? title, int? priority, ITicketRepository repo) =>
{
	if (string.IsNullOrWhiteSpace(title)){
        	return Results.BadRequest(new { error = "Параметр 'title' обязателен" });
	}
	if (!priority.HasValue || priority.Value<=0){
		return Results.BadRequest(new { error = "Параметр 'priority' обязателен и должен быть больше 0"});
	}

	var newTicket = repo.Create(title, priority.Value);
    	return Results.Created($"/api/tickets/{newTicket.Id}", newTicket);
});

app.MapGet("/status/unauthorized", () => Results.Unauthorized());

app.MapGet("/status/forbidden", () => Results.StatusCode(403));

app.MapGet("/status/custom/418", () => Results.StatusCode(418));

app.MapGet("/redirect/old-tickets", () => Results.LocalRedirect("/api/tickets"));

app.MapGet("/redirect/ticket/{id:int}", (int id) =>
		Results.RedirectToRoute("ticket-details", new { id }));

app.MapGet("/files/readme", () =>
{
	const string filePath = "files/readme.txt";
    	var fullPath = Path.Combine(app.Environment.WebRootPath, filePath);
    	if (!File.Exists(fullPath)) return Results.NotFound("Файл не найден");
    	return Results.File(filePath, contentType: "text/plain", fileDownloadName: "readme.txt");
});

app.MapGet("/throw", () =>
{
	throw new InvalidOperationException("Это тестовое исключение для проверки обработчика ошибок.");
});

app.MapGet("/error/exception", () =>
{
	return Results.Problem(
        	title: "Внутренняя ошибка сервера",
        	detail: "Произошла непредвиденная ошибка. Администратор уведомлён.",
        	statusCode: 500
    	);
});

app.MapGet("/error/status/{code:int}", (int code) =>
{
	var description = code switch
    	{
        	400 => "Bad Request - неверный запрос",
        	401 => "Unauthorized - требуется аутентификация",
        	403 => "Forbidden - доступ запрещён",
        	404 => "Not Found - ресурс не найден",
        	418 => "I'm a teapot - шуточный код",
        	_ => $"Ошибка HTTP {code}"
    	};
    	return Results.Json(new { statusCode = code, message = description }, statusCode: code);
});

app.Run();

