using System;
using System.Collections.Generic;

namespace ksp1.Models.ViewModels
{
    public class OdemeTakvimiViewModel
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthLabel { get; set; } = string.Empty;
        public decimal PlannedThisMonthTotal { get; set; }
        public decimal PaidThisMonthTotal { get; set; }
        public decimal OverdueTotal { get; set; }
        public decimal UpcomingWeekTotal { get; set; }
        public List<OdemeTakvimiEventViewModel> Events { get; set; } = new();
        public List<OdemeTakvimiEventViewModel> UpcomingPayments { get; set; } = new();
        public List<OdemeTakvimiEventViewModel> OverduePayments { get; set; } = new();
        public List<OdemeTakvimiEventViewModel> RecentPayments { get; set; } = new();
    }

    public class OdemeTakvimiEventViewModel
    {
        public int Id { get; set; }
        public int CariId { get; set; }
        public string CariAd { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsManualPlan { get; set; }
    }
}
