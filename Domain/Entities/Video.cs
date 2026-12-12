using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Video
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = "Processing";
        public string OriginalUrl { get; set; } = string.Empty;
        public int UploadedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? Transcript { get; set; }
        public string? Summary { get; set; }
        public string SummaryStatus { get; set; } = "None";

        public List<VideoVersion> Versions { get; set; } = new();
    }
}
