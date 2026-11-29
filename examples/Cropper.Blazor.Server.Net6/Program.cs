using Cropper.Blazor.Extensions;
using Cropper.Blazor.Server.Net6.Data;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

long maximumReceiveMessageSize = 128 * 1024;
string? configuredSignalRSize = Environment.GetEnvironmentVariable("CROPPER_SIGNALR_MAX_RECEIVE_MESSAGE_SIZE");
if (long.TryParse(configuredSignalRSize, out long parsedSignalRSize) && parsedSignalRSize > 0)
{
    maximumReceiveMessageSize = parsedSignalRSize;
}

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor()
    .AddHubOptions(options =>
    {
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
        options.EnableDetailedErrors = false;
        options.HandshakeTimeout = TimeSpan.FromSeconds(15);
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);
        options.MaximumParallelInvocationsPerClient = 1;
        options.MaximumReceiveMessageSize = maximumReceiveMessageSize;
        options.StreamBufferCapacity = 10;
    });
builder.Services.AddCropper();
builder.Services.AddMudServices();
builder.Services.AddSingleton<WeatherForecastService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
