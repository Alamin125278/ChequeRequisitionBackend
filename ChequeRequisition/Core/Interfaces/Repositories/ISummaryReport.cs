using ChequeRequisiontService.Core.Dto.SummaryReport;

namespace ChequeRequisiontService.Core.Interfaces.Repositories
{
    public interface ISummaryReport
    {
        Task<IEnumerable<BranchWiseBillDto>> GetSummaryReportAsync(
            int BankId,
            DateOnly fromDate, 
            DateOnly toDate,int? severity,bool? AgentType,string? AccFlag,CancellationToken cancellationToken=default);
        Task<IEnumerable<SummaryReportDto>> GetCourierSummaryReportAsync(
            int BankId,
            DateOnly fromDate, 
            DateOnly toDate,int Severity,bool AgentType,string? CourierCode,CancellationToken cancellationToken=default);

        Task<IEnumerable<DailyProductionReportDto>> GetDailyProductionReportAsync(DateTime date,CancellationToken cancellationToken=default);
        Task<IEnumerable<ConsumptionReportDto>> GetConsumptionReportAsync(
            int BankId,
            DateOnly fromDate, 
            DateOnly toDate, int? Severity, CancellationToken cancellationToken=default);

        Task<IEnumerable<AgentReceiptDto>> GetAgentReceiptReportAsync(
            int BankId,
            DateOnly RequestDate, CancellationToken cancellationToken = default);
        Task<IEnumerable<AgentSummaryReportDto>> GetAgentSummaryReportAsync(
            int BankId,
            DateOnly RequestDate, bool? AgentType, string? Courier, int? Severity, CancellationToken cancellationToken = default);
    }
}
