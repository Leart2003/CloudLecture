using Application.Interfaces;
using Domain.Entities;
using Infrastructure.DbContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using static System.Net.WebRequestMethods;
using Microsoft.EntityFrameworkCore;




namespace Infrastructure.Services
{
    public class SummaryService : ISummaryService
    {

        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;
        private readonly HttpClient _http;
        private readonly ILogger<SummaryService> _logger;

        public SummaryService(ApplicationDbContext context, IConfiguration config, HttpClient http, ILogger<SummaryService> logger)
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
            }

            await _context.SaveChangesAsync();
            return video;
                }

        private async Task<string> Transcribe(Video video)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "audio", video.Id.ToString());
            Directory.CreateDirectory(folder);

            var chunkPattern = Path.Combine(folder, "chunk_%03d.mp3");
            await RunFfmpeg(
                $"-y -i \"{video.OriginalUrl}\" -vn -ac 1 -ar 16000 -b:a 32k " +
                $"-f segment -segment_time 600 \"{chunkPattern}\"");

            var text = new StringBuilder();

            foreach (var file in Directory.GetFiles(folder, "chunk_*.mp3").OrderBy(f => f))
            {
                using var stream = System.IO.File.OpenRead(file);
                using var form = new MultipartFormDataContent();

                form.Add(new StreamContent(stream), "file", Path.GetFileName(file));
                form.Add(new StringContent(_config["Groq:TranscriptionModel"]!), "model");
                form.Add(new StringContent("text"), "response_format");

                var language = _config["Groq:Language"];
                if (!string.IsNullOrEmpty(language))
                    form.Add(new StringContent(language), "language");

                var response = await _http.PostAsync("audio/transcriptions", form);
                response.EnsureSuccessStatusCode();

                text.AppendLine(await response.Content.ReadAsStringAsync());
            }

            Directory.Delete(folder, true);
            return text.ToString();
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
            response.EnsureSuccessStatusCode();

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

            await process!.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
                throw new Exception("FFmpeg failed");
        }
    }
}