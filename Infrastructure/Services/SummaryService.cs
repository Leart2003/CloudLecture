using Application.Interfaces;
using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Services
{
    public class SummaryService : ISummaryService
    {
        public Task<Video?> GenerateSummary(int videoId)
        {
            throw new NotImplementedException();
        }
    }
}
