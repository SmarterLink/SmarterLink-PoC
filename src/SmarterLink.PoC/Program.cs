using Microsoft.AspNetCore.Http.Extensions;
using SmarterLink.Clients;
using SmarterLink.Core.Models;
using SmarterLink.Messaging;
using SmarterLink.PoC;
using SmarterLink.PoC.Participants;
using SmarterLink.PoC.Services;
using SmarterLink.PoC.Styling;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

internal static class Program
{
    private static readonly string[] AvailableServices = ["op", "ds", "ica", "icb", "rg", "at"];

    private static async Task Main(string[] args)
    {
        var participantsToRun = args.Intersect(AvailableServices, StringComparer.OrdinalIgnoreCase).ToList();
        if (participantsToRun.Count == 0)
        {
            participantsToRun.AddRange(AvailableServices);
            // debugging...
            //participantsToRun.Remove("ds");
        }

        IHost host;
        if (participantsToRun.Contains("ds"))
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.ConfigureServices(participantsToRun);
            var app = builder.Build();

            app.MapPut("/jobs/{jobId}/config", async (string jobId, HttpRequest request, DataStore dataStore) =>
            {
                var sourceParticipantId = new ParticipantId(request.Query["sourceParticipantId"].FirstOrDefault() ?? "unspecified participant");

                await dataStore.ReceiveJobConfigAsync(sourceParticipantId, new (jobId), request);
                
                var location = request.GetEncodedUrl();
                var uriBuilder = new UriBuilder(location);
                uriBuilder.Query = "";
                location = uriBuilder.ToString();

                return Results.Created(location, null);
            });

            app.MapGet("/jobs/{jobId}/config", (string jobId, HttpRequest request, DataStore dataStore) =>
            {
                var requestingParticipantId = new ParticipantId(request.Query["requestingParticipantId"].FirstOrDefault() ?? "unspecified participant");

                if (dataStore.TryServeJobConfig(requestingParticipantId, jobId, out byte[] content, out string contentType))
                {
                    return Results.File(content, contentType);
                }

                return Results.NotFound();
            });

            app.MapPut("/components/{componentId}/{type}/{fileId}", async (string componentId, string type, string fileId, HttpRequest request, DataStore dataStore) =>
            {
                var sourceParticipantId = new ParticipantId(request.Query["sourceParticipantId"].FirstOrDefault() ?? "unspecified participant");

                await dataStore.ReceiveComponentFileAsync(sourceParticipantId, componentId, type, fileId, request);
                var location = request.GetEncodedUrl();
                var uriBuilder = new UriBuilder(location);
                uriBuilder.Query = "";
                location = uriBuilder.ToString();

                return Results.Created(location, null);
            });

            app.MapGet("/components/{componentId}/{type}/{fileId}", (string componentId, string type, string fileId, HttpRequest request, DataStore dataStore) =>
            {
                var requestingParticipantId = new ParticipantId(request.Query["requestingParticipantId"].FirstOrDefault() ?? "unspecified participant");

                if (dataStore.TryServeComponentFile(requestingParticipantId, componentId, type, fileId, out byte[] content, out string contentType))
                {
                    return Results.File(content, contentType);
                }
                
                return Results.NotFound();
            });
            
            //app.MapGet("/files/", (DataStore dataStore) => dataStore.ListFiles());

            host = app;
        }
        else
        {
            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.ConfigureServices(participantsToRun);
            host = builder.Build();
        }

        var hostTask = host.RunWithMessagingServices();

        Console.WriteLine();
        await Task.Delay(250);

        await ConfigureWindow(participantsToRun);

        await hostTask;
    }

    private static void ConfigureServices(this IServiceCollection services, IList<string> participantsToRun)
    {
        Console.WriteLine($"Configuring services for {string.Join(", ", participantsToRun)}");

        // TODO:
        // Override configuration 

        services.AddSmarterLinkClients();
        services.AddMessagingServices(participantsToRun.Count == 1 ? participantsToRun[0] : "PoC");
        services.AddPoCServices(participantsToRun);
    }

    private static async Task ConfigureWindow(IList<string> servicesToRun)
    {
        var isRunningSolo = servicesToRun.Count == 1;
        var tileWindow = isRunningSolo;
        var primaryService = servicesToRun.FirstOrDefault("(none found)");

        if (isRunningSolo && primaryService == "op")
        {
            servicesToRun = ["op", "hmi", "id"];
        }

        Console.Title = "SmarterLink PoC - Services: " + string.Join(", ", servicesToRun);

        if (tileWindow)
        {
            Console.WindowWidth = (Console.LargestWindowWidth / 3) - 5;
            Console.WindowHeight = (Console.LargestWindowHeight / 2) - 5;
        }
        else
        {
            Console.WindowWidth = Console.LargestWindowWidth / 2;
            Console.WindowHeight = Console.LargestWindowHeight / 2;
        }

        if (tileWindow)
        {
            await TileWindow(primaryService);
        }

        static async Task TileWindow(string serviceName)
        {
            await Task.Delay(100);

            var consoleHandle = PInvoke.GetConsoleWindow();
            var pResult = PInvoke.GetWindowRect(consoleHandle, out var windowSize);
            
            int cx = windowSize.Width;
            int cy = windowSize.Height;

            int xOffset = serviceName switch
            {
                "op" => 0,
                "ds" => 1,
                "ica" => 2,
                "icb" => 0,
                "rg" => 1,
                "at" => 2,
                _ => 0
            };
            int yOffset = serviceName switch
            {
                "op" => 0,
                "ds" => 0,
                "ica" => 0,
                "icb" => 1,
                "rg" => 1,
                "at" => 1,
                _ => 0
            };

            int x = (cx * xOffset) + 10;
            int y = (cy * yOffset) + 10;

            pResult = PInvoke.SetWindowPos(consoleHandle, HWND.Null, x, y, cx, cy, SET_WINDOW_POS_FLAGS.SWP_NOZORDER);
        }
    }

    private static void AddPoCServices(this IServiceCollection services, IList<string> servicesToRun)
    {
        services.AddSingleton<IColoringStrategy, GarishColoringStrategy>();
        services.AddTransient<DataStoreApiClient>();

        if (servicesToRun.Contains("op", StringComparer.OrdinalIgnoreCase))
        {
            services.AddSingleton<Operator>();
            services.AddSingleton<HumanMachineInterface>();
            services.AddSingleton<InspectionDevice>();

            services.AddHostedService<OperatorRunner>();
        }

        if (servicesToRun.Contains("ds", StringComparer.OrdinalIgnoreCase))
        {
            services.AddSingleton<DataStore>();
        }
        if (servicesToRun.Contains("ica", StringComparer.OrdinalIgnoreCase))
        {
            services.AddSingleton<ImageClassifierA>();
        }
        if (servicesToRun.Contains("icb", StringComparer.OrdinalIgnoreCase))
        {
            services.AddSingleton<ImageClassifierB>();
        }
        if (servicesToRun.Contains("rg", StringComparer.OrdinalIgnoreCase))
        {
            services.AddSingleton<ReportGenerator>();
        }
        if (servicesToRun.Contains("at", StringComparer.OrdinalIgnoreCase))
        {
            services.AddSingleton<AuditTrailLogger>();
        }

        services.AddHostedService(ServiceParticipantRunnerFactory);

        ServiceParticipantRunner ServiceParticipantRunnerFactory(IServiceProvider sp)
        {
            var participants = new List<ServiceParticipantBase>();

            if (servicesToRun.Contains("op", StringComparer.OrdinalIgnoreCase))
            {
                participants.Add(sp.GetRequiredService<HumanMachineInterface>());
                participants.Add(sp.GetRequiredService<InspectionDevice>());
            }
            if (servicesToRun.Contains("ds", StringComparer.OrdinalIgnoreCase))
            {
                participants.Add(sp.GetRequiredService<DataStore>());
            }
            if (servicesToRun.Contains("ica", StringComparer.OrdinalIgnoreCase))
            {
                participants.Add(sp.GetRequiredService<ImageClassifierA>());
            }
            if (servicesToRun.Contains("icb", StringComparer.OrdinalIgnoreCase))
            {
                participants.Add(sp.GetRequiredService<ImageClassifierB>());
            }
            if (servicesToRun.Contains("rg", StringComparer.OrdinalIgnoreCase))
            {
                participants.Add(sp.GetRequiredService<ReportGenerator>());
            }
            if (servicesToRun.Contains("at", StringComparer.OrdinalIgnoreCase))
            {
                participants.Add(sp.GetRequiredService<AuditTrailLogger>());
            }

            return new ServiceParticipantRunner(participants);
        }
    }
}