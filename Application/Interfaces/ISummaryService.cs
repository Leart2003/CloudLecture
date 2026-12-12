using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Interfaces
{
    public interface ISummaryService
    {
        Task<Video?> GenerateSummary(int videoId);
    }
}
