using CityWatch.Common.Models;
using CityWatch.Common.Services;
using CityWatch.Tracking.Configuration;
using CityWatch.Data;
using CityWatch.Data.Helpers;
using CityWatch.Data.Providers;
using CityWatch.Data.Services;
using CityWatch.Web.API;
using CityWatch.Web.Helpers;
using CityWatch.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;


var builder = WebApplication.CreateBuilder(args);
var Configuration = builder.Configuration;

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<CityWatchDbContext>(options => options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure()).LogTo(Console.WriteLine, LogLevel.Warning));
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.Configure<Settings>(Configuration.GetSection(Settings.Name));
builder.Services.Configure<EmailOptions>(Configuration.GetSection(EmailOptions.Email));
// HR documents (Uploads/Guards/License) - local disk, or Azure Blob when GuardDocumentStorage:UseBlobStorage is on
builder.Services.Configure<GuardDocumentStorageOptions>(Configuration.GetSection(GuardDocumentStorageOptions.Name));
builder.Services.AddSingleton<IGuardDocumentStorage, GuardDocumentStorage>();
builder.Services.AddCityWatchTracking(builder.Configuration); // Tracking feature pack (no-op unless Tracking:Enabled)
builder.Services.AddScoped<IUserAuthenticationService, UserAuthenticationService>();
builder.Services.AddScoped<IClientDataProvider, ClientDataProvider>();
builder.Services.AddScoped<IConfigDataProvider, ConfigDataProvider>();
builder.Services.AddScoped<IKpiSchedulesDataProvider, KpiSchedulesDataProvider>(); // Booking > PCAR tab
builder.Services.AddScoped<IViewDataService, ViewDataService>();
builder.Services.AddScoped<IIrDataProvider, IrDataProvider>();
builder.Services.AddScoped<IUserDataProvider, UserDataProvider>();
builder.Services.AddScoped<ICleanupService, CleanupService>();
builder.Services.AddScoped<IIncidentReportGenerator, IncidentReportGenerator>();
builder.Services.AddScoped<IAppConfigurationProvider, AppConfigurationProvider>();
builder.Services.AddScoped<IGuardLogDataProvider, GuardLogDataProvider>();
builder.Services.AddScoped<IGuardSettingsDataProvider, GuardSettingsDataProvider>();
builder.Services.AddScoped<IGuardLogReportGenerator, GuardLogReportGenerator>();
builder.Services.AddScoped<IGuardDataProvider, GuardDataProvider>();
builder.Services.AddScoped<IGuardNotificationDataProvider, GuardNotificationDataProvider>();
builder.Services.AddScoped<IIrUploadService, IrUploadService>();
builder.Services.AddScoped<IClientSiteWandDataProvider, ClientSiteWandDataProvider>();
builder.Services.AddScoped<ISiteLogUploadService, SiteLogUploadService>();
// api/SiteLogFast - performance copy of the daily site log dump. See docs/SCHEDULER-FAST-API.md
builder.Services.AddScoped<ISiteLogUploadFastService, SiteLogUploadFastService>();
builder.Services.AddScoped<IGuardLogReportFastGenerator, GuardLogReportFastGenerator>();
builder.Services.AddScoped<IKeyVehicleLogReportFastGenerator, KeyVehicleLogReportFastGenerator>();
builder.Services.AddScoped<IKeyVehicleLogReportGenerator, KeyVehicleLogReportGenerator>();
builder.Services.AddScoped<IPatrolDataReportService, PatrolDataReportService>();
builder.Services.AddScoped<IGuardLogZipGenerator, GuardLogZipGenerator>();
builder.Services.AddScoped<IDropboxService, DropboxService>();
builder.Services.AddScoped<IGuardLoginDetailService, GuardLoginDetailService>();
builder.Services.AddScoped<IDropboxMonitorService, DropboxMonitorService>();
builder.Services.AddScoped<IKeyVehicleLogDocketGenerator, KeyVehicleLogDocketGenerator>();
builder.Services.AddScoped<IAuditLogViewDataService, AuditLogViewDataService>();
builder.Services.AddScoped<IClientSiteViewDataService, ClientSiteViewDataService>();
builder.Services.AddScoped<IClientSiteRadioStatusDataProvider, ClientSiteRadioStatusDataProvider>();
builder.Services.AddScoped<IGuardReminderService, GuardReminderService>();
builder.Services.AddScoped<IClientSiteActivityStatusDataProvider, ClientSiteActivityStatusDataProvider>();
builder.Services.AddScoped<IRadioCheckViewDataService, RadioCheckViewDataService>();
builder.Services.AddScoped<IRadioChecksActivityStatusService, RadioChecksActivityStatusService>();
builder.Services.AddScoped<ISiteEventLogDataProvider, SiteEventLogDataProvider>();
builder.Services.AddScoped<ISmsService, SmsService>();
builder.Services.AddScoped<ISmsSenderProvider, SmsSenderProvider>();
builder.Services.AddScoped<ISmsGlobalService, SmsGlobalService>();
builder.Services.AddScoped<ISignalRNotificationService, SignalRNotificationService>();
builder.Services.AddScoped<ITimesheetReportGenerator, TimesheetReportGenerator>();
builder.Services.AddScoped<IRosterReportGenerator, RosterReportGenerator>();
builder.Services.AddScoped<IGuardRosterReportGenerator, GuardRosterReportGenerator>();
builder.Services.AddScoped<ILogbookDataService, LogbookDataService>();
builder.Services.AddScoped<ICertificateGenerator, CertificateGenerator>();
builder.Services.AddScoped<IRPLCertificateGeneratorService, RPLCertificateGeneratorService>();
// Bulk Certificate Release progress: the job outlives the request that starts it, so the
// store and the service that owns the background task are both singletons.
builder.Services.AddSingleton<IBulkCertificateJobStore, BulkCertificateJobStore>();
builder.Services.AddSingleton<IBulkCertificateReleaseService, BulkCertificateReleaseService>();
builder.Services.AddScoped<IMobileAppDataServices, MobileAppDataServices>();
builder.Services.AddScoped<IPatrolRandomisationService, PatrolRandomisationService>();

/* AI Assistance on /Incident/Register.

   The model provider is Claude, configured from the "Ai" section - the same provider, section name
   and settings shape SmartRosterAI uses. Both providers sit behind typed HttpClients so base
   address, timeout and handler lifetime are configured in one place. */
builder.Services.Configure<CityWatch.Web.Models.AiOptions>(
    builder.Configuration.GetSection(CityWatch.Web.Models.AiOptions.SectionName));
builder.Services.Configure<CityWatch.Web.Models.AiAssistanceSettings>(
    builder.Configuration.GetSection(CityWatch.Web.Models.AiAssistanceSettings.Name));

builder.Services.AddHttpClient<IAiService, AiService>((provider, client) =>
{
    var aiOptions = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<CityWatch.Web.Models.AiOptions>>().Value;
    client.BaseAddress = new Uri(aiOptions.BaseAddress);
    client.Timeout = TimeSpan.FromSeconds(aiOptions.RequestTimeoutSeconds);
});

builder.Services.AddHttpClient<ILanguageToolService, LanguageToolService>((provider, client) =>
{
    var aiSettings = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<CityWatch.Web.Models.AiAssistanceSettings>>().Value;
    client.BaseAddress = new Uri(aiSettings.LanguageToolBaseAddress);
    client.Timeout = TimeSpan.FromSeconds(aiSettings.TimeoutSeconds);
});

builder.Services.AddScoped<IMobileAppDataServices, MobileAppDataServices>();

builder.Services.AddScoped<IAlertEmailServices, AlertEmailServices>();
builder.Services.AddScoped<IFilePlayedDataProvider, FilePlayedDataProvider>();
builder.Services.AddScoped<IFilePlayedSummaryService, FilePlayedSummaryService>();
builder.Services.AddScoped<ISmartWandReportZipGenarator, SmartWandReportZipGenarator>();
builder.Services.AddScoped<IWandStrikeReportDataService, WandStrikeReportDataService>();
builder.Services.AddScoped<ITagHistoryReportGenerator, TagHistoryReportGenerator>();

builder.Services.AddHostedService<ShiftCancellationEmailBackgroundService>();

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizePage("/Index");
    options.Conventions.AuthorizeFolder("/Admin");
    options.Conventions.AuthorizeFolder("/Incident");
    options.Conventions.AuthorizeFolder("/Reports");
    options.Conventions.AuthorizeFolder("/Develop");
    options.Conventions.AuthorizeFolder("/Radio");
});

// Compress dynamic responses (JSON report payloads shrink ~10x over the wire)
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(120);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin",
        builder =>
        {
            builder.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
        });
});
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 2147483648; // 2GB
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 2147483648; // 2GB
});


//builder.Services.Configure<CookiePolicyOptions>(options =>
//{

//    builder.Services.AddHttpContextAccessor();
//    builder.Services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();

//});

//builder.Services.AddHttpContextAccessor();

//builder.Services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();    
}

app.UseResponseCompression();
app.UseCors("AllowSpecificOrigin");
AuthUserHelper.Configure(app.Services.GetService<IHttpContextAccessor>());
app.UseHttpsRedirection();
app.UseGuardDocumentBlobFallback(); // before UseStaticFiles: HR documents no longer on disk come from Blob
app.UseStaffDocsDownloadAudit(); // before UseStaticFiles: every SOP / staff document download goes into the Download Logs
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
// Configure the HTTP request pipeline.
app.MapHub<UpdateHub>("/updateHub");
app.MapHub<MobileAppSignalRHub>("/MobileAppSignalRHub");
app.MapCityWatchTracking(); // Tracking feature pack (no-op unless Tracking:Enabled)
app.Run();