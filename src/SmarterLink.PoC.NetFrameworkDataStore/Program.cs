using SmarterLink.Bootstrapping;
using System;
using System.Threading.Tasks;

namespace SmarterLink.PoC.NetFrameworkDataStore
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var config = new SmarterLinkConfig(
                new TopicConfig("my-site", "my-area", "my-sub-area", "my-station"),
                new MqttConfig("NetFrameworkDataStore"));
            
            var bootstrapper = new SmarterLinkBootstrapper(config);
            bootstrapper.AddConsoleLogging();

            await bootstrapper.StartAsync();

            var dataStoreClient = bootstrapper.GetDataStoreClient();
            
            dataStoreClient.Notifications.RegisterCatchAllStandardEventHandler((msg, _) =>
            {
                Console.WriteLine($"Received: {msg}");

                return Task.CompletedTask;
            });

            Console.WriteLine("DataStore started.");
            Console.WriteLine("Waiting for messages.");
            Console.WriteLine("");

            Console.WriteLine("Press Enter to exit...");
            Console.ReadLine();
        }
    }
}
