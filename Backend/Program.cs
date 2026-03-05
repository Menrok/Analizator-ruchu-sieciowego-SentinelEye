using Backend.Services;
using Backend.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();
builder.Services.AddSignalR();

builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddSingleton<ZeekLogService>();
builder.Services.AddSingleton<ZeekNoticeService>();
builder.Services.AddSingleton<GeoIpService>();
builder.Services.AddSingleton<KpiService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ZeekLogService>());

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.MapHub<ConnectionHub>("/connectionHub");

app.Run();
