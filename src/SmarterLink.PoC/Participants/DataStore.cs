using SmarterLink.Clients;
using SmarterLink.Core.Models;
using SmarterLink.PoC.Styling;
using System.Diagnostics;

namespace SmarterLink.PoC.Participants;

internal class DataStore : ServiceParticipantBase
{
    private readonly Dictionary<string, (string contentType, string filename)> filesById = new();
    private readonly DataStoreClient smarterLink;

    public DataStore(DataStoreClient client, IColoringStrategy coloringStrategy, IConfiguration configuration) : base("data-store", coloringStrategy)
    {
        this.smarterLink = client;
    }

    public async Task ReceiveJobConfigAsync(ParticipantId sourceParticipantId, JobId jobId, HttpRequest request)
    {
        var bufferLength = (int)(request.ContentLength ?? 0);
        var bytes = new byte[bufferLength];
        await request.Body.ReadExactlyAsync(bytes, 0, bufferLength);
        string filename = GetJobConfigFilename(jobId);
        
        var dir = new DirectoryInfo(Path.GetDirectoryName(filename)!);
        dir.Create();
        await File.WriteAllBytesAsync(filename, bytes);

        var metadataFilename = filename + ".metadata.txt";
        await File.WriteAllTextAsync(metadataFilename, $"source participant: {sourceParticipantId}");

        this.Say($"Received Config File for Job {jobId.Value} from [orange4_1 on silver]{sourceParticipantId.Value}[/]", "vv");
    }

    internal bool TryServeJobConfig(ParticipantId requestingParticipantId, JobId jobId, out byte[] content, out string contentType)
    {
        content = [];
        contentType = "text/plain";

        string filename = GetJobConfigFilename(jobId);

        if (File.Exists(filename))
        {
            content = File.ReadAllBytes(filename);

            this.Say($"Serving Config File for Job {jobId.Value} to [silver on orange4_1]{requestingParticipantId.Value}[/]", "^^");
            return true;
        }

        return false;
    }

    public async Task ReceiveComponentFileAsync(ParticipantId sourceParticipantId, ComponentId componentId, string type, string fileId, HttpRequest request)
    {
        var bufferLength = (int)(request.ContentLength ?? 0);
        var bytes = new byte[bufferLength];
        await request.Body.ReadExactlyAsync(bytes, 0, bufferLength);

        var filename = Path.Combine(Path.GetTempPath(), "SmarterLink", type, componentId.Value, fileId);
        var dir = new DirectoryInfo(Path.GetDirectoryName(filename)!);
        dir.Create();
        await File.WriteAllBytesAsync(filename, bytes);

        var metadataFilename = filename + ".metadata.txt";
        await File.WriteAllTextAsync(metadataFilename, $"source participant: {sourceParticipantId}");

        // TODO: also keep track of source participant, type, and componentId so that we can enumerate URIs to query files.
        this.filesById[fileId] = (request.ContentType ?? string.Empty, filename);

        if (type == "images")
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = Path.GetDirectoryName(filename),
                UseShellExecute = true
            });
        }

        this.Say($"Received \"{type}\" file {fileId} from [orange4_1 on silver]{sourceParticipantId.Value}[/]", "vv");
    }

    internal bool TryServeComponentFile(ParticipantId requestingParticipantId, ComponentId componentId, string type, string fileId, out byte[] content, out string contentType)
    {
        content = [];
        contentType = string.Empty;

        if (this.filesById.TryGetValue(fileId, out var entry))
        {
            content = File.ReadAllBytes(entry.filename);
            contentType = entry.contentType;

            this.Say($"Serving \"{type}\" file {fileId} to [silver on orange4_1]{requestingParticipantId.Value}[/]", "^^");
            return true;
        }

        return false;
    }

    private static string GetJobConfigFilename(JobId jobId)
        => Path.Combine(Path.GetTempPath(), "SmarterLink", "jobs", jobId.Value, "config.txt");
}
