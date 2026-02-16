using MyApi.Model;
using MyApi.DTO;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace MyApi.Utils
{
    public static class CollectMoneyUtils
    {
        public class ValidationResult
        {
            public string DenominationJson { get; set; } = "[]";
            public bool IsValid { get; set; } = false;
            public string ErrorMessage { get; set; } = string.Empty;
        }

        public static async Task<ValidationResult> ValidateAndPrepareDenominationsAsync(
            ApplicationDbContext context, 
            DenominationDTO[]? denominations,
            bool allowEmptyStacker = false)
        {
            // Query inventory where In_Stacker > 0
            var recycleModulesInventory = await context.Inventory
                .Where(i => i.In_Stacker > 0)
                .ToDictionaryAsync(i => i.Denom, i => i.In_Stacker);

            // Check if inventory is empty and if empty stacker is allowed
            if (!allowEmptyStacker && !recycleModulesInventory.Any())
            {
                return new ValidationResult
                {
                    DenominationJson = "[]",
                    IsValid = false,
                    ErrorMessage = "Zero recycle module, collect money process is not allowed"
                };
            }

            string denominationJson = "[]"; // Initialize with default empty array

            // Validate the request denominations against the actual In_Stacker inventory
            if (denominations != null && denominations.Any())
            {
                foreach (var denom in denominations)
                {
                    if (denom.Qty <= 0) {
                        return new ValidationResult{
                            DenominationJson="[]",
                            IsValid=false,
                            ErrorMessage = $"Incorrect request qty for denom ${denom.Denom} : ${denom.Qty}."
                        };
                    }
                    if (!recycleModulesInventory.ContainsKey(denom.Denom))
                    {
                        // Return ValidationResult with error message if a denomination is not available
                        return new ValidationResult
                        {
                            DenominationJson = "[]",
                            IsValid = false,
                            ErrorMessage = $"Denomination {denom.Denom} is not available in the machine."
                        };
                    }

                    if (denom.Qty > recycleModulesInventory[denom.Denom])
                    {
                        // Return ValidationResult with error message if requested quantity exceeds available quantity
                        return new ValidationResult
                        {
                            DenominationJson = "[]",
                            IsValid = false,
                            ErrorMessage = $"Insufficient quantity for denomination {denom.Denom}. Available: {recycleModulesInventory[denom.Denom]}, Requested: {denom.Qty}"
                        };
                    }
                }

                // Serialize the valid denominations
                var denominationList = denominations.Select(d => new { denom = d.Denom, qty = d.Qty }).ToList();
                denominationJson = JsonSerializer.Serialize(denominationList);
            }
            else
            {
                // update: 20250113 -> return empty array for this case

                // Original logic -> collect all
                // If no denominations are provided, serialize the available inventory
                //var recycleList = recycleModulesInventory.Select(i => new { denom = i.Key, qty = i.Value }).ToList();
                //denominationJson = JsonSerializer.Serialize(recycleList);
            }

            // Return valid result
            return new ValidationResult
            {
                DenominationJson = denominationJson,
                IsValid = true,
                ErrorMessage = string.Empty
            };
        }

    
    
        public static ValidationResult ValidateWipRequest(MachineRequest? wipRequest){
            var result = new ValidationResult();

            if (wipRequest == null){
                result.ErrorMessage = "Incorrect ID";
                return result;
            }

            // Check if the request is of type "endofday"
            if (wipRequest.Request != "endofday")
            {
                result.ErrorMessage = $"WIP type must be endofday: {wipRequest.Request}";
                return result;
            }

            // Check if the status is "WIP"
            if (wipRequest.Status != "WIP")
            {
                result.ErrorMessage = $"WIP status must be WIP: {wipRequest.Status}";
                return result;
            }  

            // If all validations pass
            result.IsValid = true;
            return result;
        }
    }
}
