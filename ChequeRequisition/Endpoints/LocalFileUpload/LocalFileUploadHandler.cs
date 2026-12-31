using BuildingBlocks.CQRS;
using ChequeRequisiontService.Core.Dto.Auth;
using ChequeRequisiontService.Core.Dto.Requisition;
using ChequeRequisiontService.Core.Interfaces.Repositories;
using ChequeRequisiontService.Models.CRDB;
using FluentValidation;
using Mapster;
using System.Numerics;
using System.Windows.Input;

namespace ChequeRequisiontService.Endpoints.LocalFileUpload;

public record LocalFileUploadCommand(int BankId,string BranchName, string AccountNo,string RoutingNo,string StartNo,string EndNo,string ChequeType,string ChequePrefix,string MicrNo,string Series, string AccountName,string CusAddress,int BookQty,int TransactionCode, int Leaves,string CourierCode,string ReceivingBranchName,int Serverity,string RequestDate,string? AgentNum,string HomeBranchCode,string DeliveryBranchCode,Boolean IsAgent,string AccFlag,string? DistId,string? QrId,string? SecurityCode,string? TokenText,string? CoverText) :ICommand<LocalFileUploadResult>;

public record BulkLocalFileUploadCommand(List<LocalFileUploadCommand> Items) : ICommand<LocalFileUploadResult>;

public record LocalFileUploadResult(bool IsSuccess, string Message);

public class BulkLocalFileUploadHandler(
    IBranchRepo branchRepo,
    ILocalFileUploadRepo localFileUploadRepo,
    AuthenticatedUserInfo authenticatedUserInfo
) : ICommandHandler<BulkLocalFileUploadCommand, LocalFileUploadResult>
{


    private static int GetChequeStatus(LocalFileUploadCommand item)
    {
     
        bool isValid = false;

        // Current Account
        if (item.ChequeType == "Current")
        {
            if (item.Leaves == 25)
                isValid = new[] { "CONV", "TQW", "AYM" }.Contains(item.AccFlag);

            else if (item.Leaves == 50 || item.Leaves == 10)
                isValid = item.AccFlag == "CONV";
        }

        // Savings Account
        else if (item.ChequeType == "Savings")
        {
            if (item.Leaves == 10)
                isValid = item.AccFlag != "IMP";

            else if (item.Leaves == 20)
                isValid = true;
        }

        // PO Account
        else if (item.ChequeType == "PO")
        {
            isValid = item.Leaves == 100 && item.AccFlag == "CONV";
        }

        // TAQIMP Special Restriction
        if (item.AccFlag == "TAQIMP")
        {
            isValid =
                item.ChequeType == "Savings" &&
                (item.Leaves == 10 || item.Leaves == 20);
        }

        return isValid ? 3 : 2;
    }

    public async Task<LocalFileUploadResult> Handle(BulkLocalFileUploadCommand request, CancellationToken cancellationToken)
    {
        var requisitionDtos = new List<RequisitionDto>();


        foreach (var item in request.Items)
        {
            int branchId;
            int receivingBranchId;
            if (item.BankId == 10)
            {
                var branch = await branchRepo.GetIdAsync(item.BankId, item.BranchName, item.HomeBranchCode, item.RoutingNo, cancellationToken);
                branchId = branch != null ? branch.Id : 0;
                if (branchId == 0) return new LocalFileUploadResult(false, $"Branch '{item.BranchName}' not found.");
            }
            else if (item.ChequeType == "Payment Order" || item.ChequeType=="FDR" || item.ChequeType == "MTDR" || item.ChequeType == "POA" || item.ChequeType == "POI" || item.BankId==8||item.BankId==6)
            {
                if (item.BankId == 1)
                {
                    var branch = await branchRepo.GetIdAsync(item.BankId, item.ReceivingBranchName, "PO", item.RoutingNo, cancellationToken);
                    branchId = branch != null ? branch.Id : 0;
                    if (branchId == 0) return new LocalFileUploadResult(false, $"Branch '{item.BranchName}' not found.");
                }
                else
                {
                    var branch = await branchRepo.GetIdAsync(item.BankId, item.BranchName, "PO", item.RoutingNo, cancellationToken);
                    branchId = branch != null ? branch.Id : 0;
                    if (branchId == 0) return new LocalFileUploadResult(false, $"Branch '{item.BranchName}' not found.");
                }
            }
            else if (item.BankId == 9)
            {
                var branch = await branchRepo.GetIdAsync(item.BankId, item.BranchName, "IBBL", null, cancellationToken);
                branchId = branch != null ? branch.Id : 0;
                if (branchId == 0) return new LocalFileUploadResult(false, $"Branch '{item.BranchName}' not found.");
            }
            else if (item.IsAgent) // ✅ Agent check re-enabled
            {
                var branch = await branchRepo.GetIdAsync(item.BankId, item.BranchName, item.HomeBranchCode, "Agent", cancellationToken);
                branchId = branch != null ? branch.Id : 0;

                if (branchId == 0)
                    return new LocalFileUploadResult(false, $"Agent Branch '{item.BranchName}' not found.");
            }
            else
            {
                var branch = await branchRepo.GetIdAsync(item.BankId, item.BranchName, item.HomeBranchCode,null, cancellationToken);
                branchId = branch != null ? branch.Id : 0;
                if (branchId == 0) return new LocalFileUploadResult(false, $"Branch '{item.BranchName}' not found.");

            }


            // Receiving Branch 
            if (item.BankId == 10)
            {
                var receivingBranch = await branchRepo.GetIdAsync(item.BankId, item.ReceivingBranchName, item.HomeBranchCode, item.RoutingNo, cancellationToken);
                 receivingBranchId = receivingBranch != null ? receivingBranch.Id : 0;
                if (receivingBranchId == 0) return new LocalFileUploadResult(false, $"Receiving branch '{item.ReceivingBranchName}' not found.");
            }
            else
            {
                var receivingBranch = await branchRepo.GetIdAsync(item.BankId, item.ReceivingBranchName, null, null, cancellationToken);
                 receivingBranchId = receivingBranch != null ? receivingBranch.Id : 0;
                if (receivingBranchId == 0) return new LocalFileUploadResult(false, $"Receiving branch '{item.ReceivingBranchName}' not found.");
            }
            

            var dto = item.Adapt<RequisitionDto>();
            if (!string.IsNullOrWhiteSpace(item.RequestDate) && DateOnly.TryParse(item.RequestDate, out var parsedDate))
            {
                dto.RequestDate = parsedDate.ToString("yyyy-MM-dd");
            }
            else
            {
                dto.RequestDate = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd");
            }
            dto.BranchId = branchId;
            dto.ReceivingBranchId = receivingBranchId;
            dto.Status = item.BankId == 10 ? GetChequeStatus(item): 3;

            requisitionDtos.Add(dto);
        };
        var result = await localFileUploadRepo.BulkUploadAsync(requisitionDtos, authenticatedUserInfo.Id,authenticatedUserInfo.VendorId, cancellationToken);

        return result.Success
            ? new LocalFileUploadResult(true, "Bulk upload successful.")
            : new LocalFileUploadResult(false, $"Bulk upload failed: {result.ErrorMessage}");
    }
}


