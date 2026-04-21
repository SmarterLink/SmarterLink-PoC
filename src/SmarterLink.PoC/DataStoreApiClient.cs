using Microsoft.AspNetCore.WebUtilities;
using SmarterLink.Core.Models;
using Spectre.Console;
using System.ComponentModel;

namespace SmarterLink.PoC;

public class DataStoreApiClient
{
    private readonly HttpClient httpClient;

    public DataStoreApiClient()
    {
        this.httpClient = new HttpClient();
    }

    public async Task<Location> UploadJobConfigAsync(ParticipantId sourceParticipantId, JobId jobId, byte[] buffer)
    {
        AnsiConsole.MarkupLine($"[fuchsia on grey15]{nameof(DataStoreApiClient),18}[/] [lightgoldenrod1]{sourceParticipantId.Value}[/] Uploading Config File for Job [lightgoldenrod1]{jobId.Value}[/].");

        var content = new ByteArrayContent(buffer);

        var uri = FormatJobConfigUri(jobId);
        uri = AddSourceParticipant(sourceParticipantId, uri);

        var response = await this.httpClient.PutAsync(uri, content);
        response.EnsureSuccessStatusCode();

        var result = response.Headers.Location;
        if (result == null)
        {
            throw new InvalidOperationException("No Location header in response");
        }

        return new(result);
    }

    public async Task<JobConfig> DownloadJobConfigAsync(ParticipantId requestingParticipantId, JobId jobId)
    {
        AnsiConsole.MarkupLine($"[fuchsia on grey15]{nameof(DataStoreApiClient),18}[/] [lightgoldenrod1]{requestingParticipantId.Value}[/] GETting Config File for Job [lightgoldenrod1]{jobId.Value}[/].");

        var uri = FormatJobConfigUri(jobId);
        uri = AddRequestingParticipant(requestingParticipantId, uri);

        var response = await this.httpClient.GetAsync(uri);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<JobConfig>() ?? throw new InvalidOperationException($"Unable to deserialise {nameof(JobConfig)}.");
    }

    public Task<string[]> ListComponentImagesAsync(ComponentId componentId, byte[] buffer) => this.ListFilesAsync(componentId, "images");
    public Task<string[]> ListComponentAnalysesAsync(ComponentId componentId, byte[] buffer) => this.ListFilesAsync(componentId, "analyses");
    public Task<string[]> ListComponentReportsAsync(ComponentId componentId, byte[] buffer) => this.ListFilesAsync(componentId, "reports");

    public Task<Location> UploadComponentImageAsync(ParticipantId sourceParticipantId, ComponentId componentId, string fileId, byte[] buffer) => this.PutComponentFileAsync(sourceParticipantId, componentId, fileId, "images", buffer);
    public Task<Location> UploadComponentAnalysisAsync(ParticipantId sourceParticipantId, ComponentId componentId, string fileId, byte[] buffer) => this.PutComponentFileAsync(sourceParticipantId, componentId, fileId, "analyses", buffer);
    public Task<Location> UploadComponentReportAsync(ParticipantId sourceParticipantId, ComponentId componentId, string fileId, byte[] buffer) => this.PutComponentFileAsync(sourceParticipantId, componentId, fileId, "reports", buffer);

    public Task<byte[]> DownloadComponentImageAsync(ParticipantId requestingParticipantId, ComponentId componentId, string fileId) => this.GetComponentFileAsync(requestingParticipantId, componentId, fileId, "images");
    public Task<byte[]> DownloadComponentAnalysisAsync(ParticipantId requestingParticipantId, ComponentId componentId, string fileId) => this.GetComponentFileAsync(requestingParticipantId, componentId, fileId, "analyses");
    public Task<byte[]> DownloadComponentReportAsync(ParticipantId requestingParticipantId, ComponentId componentId, string fileId) => this.GetComponentFileAsync(requestingParticipantId, componentId, fileId, "reports");

    private string FormatJobConfigUri(JobId jobId) => $"http://localhost:5000/jobs/{jobId.Value}/config";

    private string FormatComponentUri(ComponentId componentId, string type, string? fileId = null) => $"http://localhost:5000/components/{componentId}/{type}/{fileId}";

    private async Task<string[]> ListFilesAsync(ComponentId componentId, string type)
    {
        var response = await this.httpClient.GetAsync(this.FormatComponentUri(componentId, type));
        response.EnsureSuccessStatusCode();

        var fileIds = await response.Content.ReadFromJsonAsync<string[]>();
        return fileIds ?? [];
    }

    private async Task<Location> PutComponentFileAsync(ParticipantId sourceParticipantId, ComponentId componentId, string fileId, string type, byte[] buffer)
    {
        AnsiConsole.MarkupLine($"[fuchsia on grey15]{nameof(DataStoreApiClient),18}[/] [lightgoldenrod1]{sourceParticipantId.Value}[/] PUTting Component File [lightgoldenrod1]{fileId}[/] in collection [lightgoldenrod1]{type}[/]");

        var content = new ByteArrayContent(buffer);

        var uri = AddSourceParticipant(sourceParticipantId, this.FormatComponentUri(componentId, type, fileId));

        var response = await this.httpClient.PutAsync(uri, content);
        response.EnsureSuccessStatusCode();

        var result = response.Headers.Location;
        if (result == null)
        {
            throw new InvalidOperationException("No Location header in response");
        }

        return new (result);
    }

    private async Task<byte[]> GetComponentFileAsync(ParticipantId requestingParticipantId, ComponentId componentId, string fileId, string type)
    {
        AnsiConsole.MarkupLine($"[fuchsia on grey15]{nameof(DataStoreApiClient),18}[/] [lightgoldenrod1]{requestingParticipantId.Value}[/] GETting Component File [lightgoldenrod1]{fileId}[/] from collection [lightgoldenrod1]{type}[/]");

        var uri = AddRequestingParticipant(requestingParticipantId, this.FormatComponentUri(componentId, type, fileId));

        var response = await this.httpClient.GetAsync(uri);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync();
    }

    private static string AddParticipant(ParticipantId participantId, string uri, string prefix)
        => QueryHelpers.AddQueryString(uri, $"{prefix}ParticipantId", participantId.Value);

    private static string AddSourceParticipant(ParticipantId participantId, string uri)
        => AddParticipant(participantId, uri, "source");

    private static string AddRequestingParticipant(ParticipantId participantId, string uri) 
        => AddParticipant(participantId, uri, "requesting");
}
