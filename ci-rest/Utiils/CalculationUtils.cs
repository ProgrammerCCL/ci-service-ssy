using MyApi.Model;
using System.Text.Json;

namespace MyApi.Utils
{
    public static class CalculationUtils
    {
        /// <summary>
        /// Calculates the total cash inventory value from a collection of Inventory items.
        /// </summary>
        /// <param name="inventoryItems">The collection of Inventory items.</param>
        /// <returns>The total cash inventory value.</returns>
        public static double CalculateCashAmount(IEnumerable<Inventory> inventoryItems)
        {
            if (inventoryItems == null || !inventoryItems.Any())
            {
                return 0;
            }

            return (double)inventoryItems.Sum(item => item.Value * item.InventoryQty);
        }

        public static double? CalculateWipDenom(MachineRequest wip)
        {
            var denomData = new List<dynamic>();
            try
            {
                denomData = JsonSerializer.Deserialize<List<dynamic>>(wip.Denom ?? "[]") ?? new List<dynamic>();
            }
            catch (Exception ex)
            {
                // Log exception (optional)
                Console.WriteLine($"Error parsing Denom: {ex.Message}");
                return null;
            }

            var totalAmount = denomData
                .Where(denom => denom is JsonElement element &&
                                element.TryGetProperty("denom", out var _) &&
                                element.TryGetProperty("qty", out var _) &&
                                element.TryGetProperty("iscashin", out var _))
                .Sum(denom =>
                {
                    var element = (JsonElement)denom;

                    // Handle "iscashin"
                    bool isCashIn = element.GetProperty("iscashin").ValueKind == JsonValueKind.True ||
                                    (element.GetProperty("iscashin").ValueKind == JsonValueKind.String &&
                                    bool.TryParse(element.GetProperty("iscashin").GetString(), out var parsedIsCashIn) && parsedIsCashIn);

                    // Handle "denom"
                    double value = element.GetProperty("denom").ValueKind switch
                    {
                        JsonValueKind.String => double.TryParse(element.GetProperty("denom").GetString(), out var parsedValue) ? parsedValue : 0.0,
                        JsonValueKind.Number => element.GetProperty("denom").GetDouble(),
                        _ => 0.0
                    };

                    // Handle "qty"
                    int qty = element.GetProperty("qty").ValueKind switch
                    {
                        JsonValueKind.Number => element.GetProperty("qty").GetInt32(),
                        JsonValueKind.String => int.TryParse(element.GetProperty("qty").GetString(), out var parsedQty) ? parsedQty : 0,
                        _ => 0
                    };

                    // Calculate refund amount
                    return isCashIn ? value * qty : -1 * value * qty; // Add for cash in, subtract for cash out
                });

            return totalAmount;
        }

        public static double CalculateDispenseRemain (double amount, List<Inventory> inventories)
        {
            var remainingAmount = amount;

            foreach (var denomination in inventories.Where(inv => inv.In_Stacker > 0).OrderByDescending(inv => inv.Value))
            {
                var denomValue = denomination.Value;
                var denomQty = denomination.In_Stacker;

                // How many of this denomination can we use?
                var denomUsed = Math.Min((int)(remainingAmount / denomValue), denomQty);

                // Subtract the amount dispensed by this denomination
                remainingAmount -= denomUsed * denomValue;

                // If the remaining amount is 0, we can dispense the requested amount
                if (remainingAmount == 0)
                    break;
            }

            return remainingAmount;
        }




    }

}