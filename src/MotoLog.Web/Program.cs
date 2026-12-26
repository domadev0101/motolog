using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using MotoLog.Web;
using MotoLog.Web.Components;
using MotoLog.Web.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

StorageLocation storageLocation = StorageLocation.Resolve(
    builder.Configuration[StorageLocation.SettingName],
    builder.Environment.ContentRootPath);
if (storageLocation is StorageLocation.Found found)
{
    builder.Services.AddMotorcycleState(found.DatabasePath);
    builder.Services.AddHistory(found.DatabasePath);
}

// Known only after the modules have started, which is before the first request.
StorageStatus storageStatus = new StorageStatus.NotReady("The app is still starting.");
builder.Services.AddSingleton(_ => storageStatus);

var app = builder.Build();

storageStatus = await StorageStartUp.RunAsync(storageLocation, app.Services, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
