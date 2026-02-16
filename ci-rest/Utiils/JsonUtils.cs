using MyApi.Model;
using System.Text.Json;

namespace MyApi.Utils
{
    public static class JsonUtils
    {
        public static object ConvertMachineRequestToJson(MachineRequest machineRequest)
        {
            // Deserialize the Denom field (string) into a JSON object
            var denomJson = string.IsNullOrWhiteSpace(machineRequest.Denom) 
                ? null 
                : JsonSerializer.Deserialize<object>(machineRequest.Denom);

            return new {
                machineRequest.ID,
                machineRequest.ReqID,
                machineRequest.POSID,
                machineRequest.MachineID,
                machineRequest.Request,
                machineRequest.DateTimeReq,
                machineRequest.Cancel_Request,
                machineRequest.Amount,
                machineRequest.Cashin,
                machineRequest.Change,
                Denom = denomJson, // Use the deserialized JSON object
                machineRequest.StatusCoin,
                machineRequest.StatusNote,
                machineRequest.ErrorURL,
                machineRequest.Status,
                machineRequest.DateTimeFinish,
                machineRequest.SyncStatus
            };
        }
    }
}
