using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Xml.Linq;
using System.Text;
using System.Xml;
using Newtonsoft.Json;


namespace MyApi.Utils
{
    public class CiInventory{
        private static string ENDPOINT = "/axis2/services/BrueBoxService";
        private static string CIReqId = "INVREQ";

        public static async Task<Dictionary<string, object>?> GetCiInventory(string? machineIp){
            Console.WriteLine("[INFO] Get CI Inventory Start.");
            var random = new Random();

            string reqSeq = random.Next(1000, 10000).ToString();

            if (machineIp == null || machineIp.Length == 0){
                return null;
            }

            try{
                Ping ping = new Ping();
                PingReply reply = ping.Send(machineIp);
                if (reply.Status != IPStatus.Success ){
                    Console.WriteLine($"[ERROR] Ping to ${machineIp} falied : {reply.Status}");
                    return null;
                }

                // Create the full URL and log it
                string fullUrl = $"http://{machineIp}{ENDPOINT}";

                // Create a request to send
                string reqXMLBody  = BuildInvReqXML(CIReqId,reqSeq,"0");
                // Console.WriteLine(reqXMLBody );

                // Send SOAP request
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("SOAPAction", "InventoryOperation");
                    HttpContent content = new StringContent(reqXMLBody, Encoding.UTF8, "text/xml");

                    // Sending the request
                    HttpResponseMessage response = await client.PostAsync(fullUrl, content);

                    // Reading and logging the response
                    if (response.IsSuccessStatusCode)
                    {
                        string resStr = await response.Content.ReadAsStringAsync();
                        
                        XmlDocument resXml = new XmlDocument();
                        resXml.LoadXml(resStr);

                        // Just parsing response first.
                        var parsedResult = ParseInventoryResponse(resXml);
                        Console.WriteLine("[INFO] Get CI Inventory success.");
                        return parsedResult;
                    }
                    else
                    {
                        Console.WriteLine($"[ERROR] Request failed with status code: {response.StatusCode}");
                        return null;
                    }
                }
            }catch (Exception ex){
                Console.WriteLine($"[ERROR] ${ex.Message}");
            }
            return null;
        }
    
        private static string BuildInvReqXML (string reqId, string seqNo, string bruType){
            XNamespace soapenv = "http://schemas.xmlsoap.org/soap/envelope/";
            XNamespace bru = "http://www.glory.co.jp/bruebox.xsd";

            var xml = new XDocument(
                new XElement(soapenv + "Envelope",
                    new XAttribute(XNamespace.Xmlns + "soapenv", soapenv),
                    new XAttribute(XNamespace.Xmlns + "bru", bru),
                    new XElement(soapenv + "Header"),
                    new XElement(soapenv + "Body",
                        new XElement(bru + "InventoryRequest",
                            new XElement(bru + "Id", reqId),
                            new XElement(bru + "SeqNo", seqNo),
                            new XElement(bru + "SessionID"), // Empty session ID node
                            new XElement("Option",
                                new XAttribute(bru + "type", bruType)
                            )
                        )
                    )
                )
            );

            return xml.ToString();
        }
    

        public static Dictionary<string, object> ParseInventoryResponse(XmlDocument xmlDoc)
        {
            // Initialize parsed result with Id, SeqNo, and denomination lists
            var parsedResult = new Dictionary<string, object>
            {
                { "id", "" },
                { "seqNo", "" },
                { "denominations", new List<Dictionary<string, object>>() }
            };

            // Set up namespace manager to handle namespaces
            XmlNamespaceManager nsManager = new XmlNamespaceManager(xmlDoc.NameTable);
            nsManager.AddNamespace("n", "http://www.glory.co.jp/bruebox.xsd");

            // Retrieve Id and SeqNo
            var idNode = xmlDoc.SelectSingleNode("//n:Id", nsManager);
            var seqNoNode = xmlDoc.SelectSingleNode("//n:SeqNo", nsManager);

            if (idNode != null)
            {
                parsedResult["id"] = idNode.InnerText;
            }

            if (seqNoNode != null)
            {
                parsedResult["seqNo"] = seqNoNode.InnerText;
            }

            // START : Work with Cash Node
            // Retrieve all Cash nodes by tag name
            XmlNodeList cashNodes = xmlDoc.GetElementsByTagName("Cash");

            if (cashNodes.Count > 0)
            {
                var denominations = new List<Dictionary<string, object>>();
                
                foreach (XmlNode cashNode in cashNodes)
                {
                    // Get the type of the Cash node
                    string type = cashNode.Attributes?["n:type"]?.Value ?? string.Empty;

                    // Check if the type is valid for our processing
                    if (type != "3" && type != "4")
                    {
                        continue;
                    }

                    // Retrieve all Denomination nodes within the current Cash node
                    var denominationNodes = cashNode.SelectNodes("Denomination");
                    if (denominationNodes == null){
                        continue;
                    }

                    foreach (XmlNode denominationNode in denominationNodes)
                    {
                        string fvRaw = denominationNode.Attributes?["n:fv"]?.Value ?? "0";
                        string pieceRaw = denominationNode["n:Piece"]?.InnerText ?? "0";

                        // Convert fv to dollars and piece to int
                        if (decimal.TryParse(fvRaw, out var fvValue) && int.TryParse(pieceRaw, out var pieceValue) && fvValue > 0)
                        {
                            decimal dollarValue = fvValue / 100;
                            string formattedFv = dollarValue.ToString("F2");

                            // Check if this fv already exists in denominations list
                            var existingEntry = denominations.FirstOrDefault(d => (string)d["fv"] == formattedFv);

                            if (existingEntry == null)
                            {
                                // Add a new entry if it doesn't exist
                                existingEntry = new Dictionary<string, object> { { "fv", formattedFv }, { "inStacker", 0 }, { "inCassette", 0 } };
                                denominations.Add(existingEntry);
                            }

                            // Update based on type
                            if (type == "4")
                            {
                                // Type "4" entries are for inStacker
                                int thisInstacker = (int)existingEntry["inStacker"] + pieceValue;
                                existingEntry["inStacker"] = thisInstacker;

                                // Check if inCassette has a value, then deduct inStacker from it
                                if ((int)existingEntry["inCassette"] > 0)
                                {
                                    existingEntry["inCassette"] = Math.Max((int)existingEntry["inCassette"] - thisInstacker, 0);
                                }
                            }
                            else if (type == "3")
                            {
                                // Type "3" entries go to inCassette if there’s a remaining balance
                                int inStackerValue = (int)existingEntry["inStacker"];
                                int inCassetteValue = Math.Max(pieceValue - inStackerValue, 0);

                                existingEntry["inCassette"] = (int)existingEntry["inCassette"] + inCassetteValue;
                            }
                        }
                    }
                }

                // Add the final denominations list to parsedResult
                parsedResult["denominations"] = denominations;
            }
            // Console.WriteLine("[DEBUG] Util result");
            // Console.WriteLine(JsonConvert.SerializeObject(parsedResult, Newtonsoft.Json.Formatting.Indented));
            return parsedResult;
        }
            
    }

}