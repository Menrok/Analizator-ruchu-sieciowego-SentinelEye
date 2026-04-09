var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpClient();
builder.Services.AddSignalR();

builder.Services.AddControllers().AddJsonOptions(options => {options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());});

builder.Services.AddSingleton<ZeekLogService>();
builder.Services.AddSingleton<ZeekNoticeService>();
builder.Services.AddSingleton<KpiService>();
builder.Services.AddSingleton<TopologyService>();

builder.Services.AddHostedService(sp => sp.GetRequiredService<ZeekLogService>());
builder.Services.AddHostedService<DashboardService>();

var app = builder.Build();

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.MapHub<ConnectionHub>("/connectionHub");

app.Run();
