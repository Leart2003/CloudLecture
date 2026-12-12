using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Application.Interfaces;
using Domain.Entities;
using Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

public class SummaryService : ISummaryService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _config;
    private readonly HttpClient _http;
    private readonly ILogger<SummaryService> _logger;

    public SummaryService(
        ApplicationDbContext context,
        IConfiguration config,
        HttpClient http,
        ILogger<SummaryService> logger)
    {
        _context = context;
        _config = config;
        _http = http;
        _logger = logger;

        _http.BaseAddress = new Uri("https://api.groq.com/openai/v1/");
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _config["Groq:ApiKey"]);
    }

    public async Task<Video?> GenerateSummary(int videoId)
    {
        var video = await _context.Videos.FirstOrDefaultAsync(v => v.Id == videoId);

        if (video is null)
            return null;

        video.SummaryStatus = "Processing";
        await _context.SaveChangesAsync();

        try
        {
            var transcript = await Transcribe(video);
            var summary = await Summarize(transcript);

            video.Transcript = transcript;
            video.Summary = summary;
            video.SummaryStatus = "Ready";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Summary failed for video {Id}", videoId);
            video.SummaryStatus = "Failed";
            video.Summary = "ERROR: " + ex.Message;
        }

        await _context.SaveChangesAsync();
        return video;
    }

    private async Task<string> Transcribe(Video video)
    {
        var audioPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.mp3");

        try
        {
            // audio only, mono, 16 kHz, small mp3 file
            await RunFfmpeg(
                $"-y -i \"{video.OriginalUrl}\" -vn -ac 1 -ar 16000 -b:a 32k \"{audioPath}\"");

            using var stream = File.OpenRead(audioPath);
            using var form = new MultipartFormDataContent();

            form.Add(new StreamContent(stream), "file", "audio.mp3");
            form.Add(new StringContent(_config["Groq:TranscriptionModel"]!), "model");
            form.Add(new StringContent("text"), "response_format");

            var language = _config["Groq:Language"];
            if (!string.IsNullOrEmpty(language))
                form.Add(new StringContent(language), "language");

            var response = await _http.PostAsync("audio/transcriptions", form);
            await EnsureOk(response);

            return await response.Content.ReadAsStringAsync();
        }
        finally
        {
            if (File.Exists(audioPath))
                File.Delete(audioPath);
        }
    }

    private async Task<string> Summarize(string transcript)
    {
        var request = new
        {
            model = _config["Groq:SummaryModel"],
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = "You summarize university lectures. Write a short overview " +
                              "followed by the key points as bullet points. " +
                              "Use the same language as the transcript."
                },
                new { role = "user", content = transcript }
            }
        };

        var json = JsonSerializer.Serialize(request);
        var response = await _http.PostAsync(
            "chat/completions",
            new StringContent(json, Encoding.UTF8, "application/json"));
        await EnsureOk(response);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;
    }

    private static async Task RunFfmpeg(string arguments)
    {
        var process = Process.Start(new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        });

        var error = await process!.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
            throw new Exception("FFmpeg failed: " + error);
    }
    private static async Task EnsureOk(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new Exception($"Groq error {(int)response.StatusCode}: {body}");
        }
    }
}