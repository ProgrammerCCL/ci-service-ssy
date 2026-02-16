using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using CIInterface;



using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;




namespace Server
{
    public class TcpChatServer
    {
        //Example Create array object

        /*
         
        // Create an array of Calculator objects
            Calculator[] calculators = new Calculator[5];

            // Initialize each Calculator object in the array
            for (int i = 0; i < calculators.Length; i++)
            {
                calculators[i] = new Calculator();
            }

            // Use the Calculator objects in the array
            double result1 = calculators[0].Add(10, 20);
            double result2 = calculators[1].Subtract(30, 15);

            // Output results
            Console.WriteLine("Result of Addition: " + result1);
            Console.WriteLine("Result of Subtraction: " + result2);

         */
        //Example Create array object

        public class Item
        {
            public string denom { get; set; }
            public string qty { get; set; }
        }


        private TcpListener _server;
        private bool _isRunning;

        CIIF cIIF = new CIIF();
        

        string CIcmd = "";

        string Amnt = "";

        string Denom = "";

        

        public TcpChatServer(int port)
        {
            _server = new TcpListener(IPAddress.Any, port);
            _server.Start();

            _isRunning = true;

            LoopClients();

            opencback();
           
        }

        public void LoopClients()
        {
            
            while (_isRunning)
            {
                TcpClient newClient = _server.AcceptTcpClient();

                Thread t = new Thread(new ParameterizedThreadStart(HandleClient));
                t.Start(newClient);
            }
        }

        public void HandleClient(object obj)
        {
            TcpClient client = (TcpClient)obj;
            StreamReader reader = new StreamReader(client.GetStream());
            StreamWriter writer = new StreamWriter(client.GetStream());

            bool bClientConnected = true;
            string sData = null;

            while (bClientConnected)
            {
                try
                {
                    // Reads from client
                    sData = reader.ReadLine();

                    if(sData == "Reset")
                    {
                        cIIF.CI_Reset();
                    }
                    //else
                    if (sData.Contains("ID("))
                    {
                        //septext(sData);
                        
                        //cIIF.Startsale(Amnt);
                        
                        cIIF.SetTnsID(septext(sData));
                    }
                    //else
                    if (sData.Contains("sale("))
                    {
                        //cIIF.Startsale("10");
                        //septext(sData);
                        //cIIF.Startsale(Amnt.ToString());
                        //cIIF.Startsale("10");

                        //Console.WriteLine(Amnt);

                        //cIIF.Startsale(Amnt);
                        cIIF.Startsale(septext(sData));
                    }
                    //else 
                    if (sData == "cancelsale")
                    {
                        cIIF.CancelSale();
                    }

                    //else
                    if (sData == "Replenis")
                    {
                        cIIF.Replenis();
                    }

                    //else
                    if (sData == "Replenis_End")
                    {
                        cIIF.Replenis_End();
                    }
                    if (sData == "GetInventory")
                    {
                        cIIF.UpdateInventory();
                    }
                    //else
                    /*if (sData.Contains("Denom("))
                    {
                        //septext(sData);

                        //cIIF.Startsale(Amnt);

                        Denom = septext(sData);
                        //writer.WriteLine("Test----"+Denom);
                        Console.WriteLine("Test----" + Denom);
                    }*/
                    //else
                    //if (sData == "CashOut")

                    if (sData.Contains("CashOut("))
                    {
                        //Denom = LstDenom(sData);
                        LstDenom(sData);

                        // Deserialize JSON to list of Item objects
                        List<Item> items = JsonConvert.DeserializeObject<List<Item>>(Denom);

                        // Create separate arrays for denom and qty
                        string[] denomArray = new string[items.Count];
                        string[] qtyArray = new string[items.Count];

                        for (int i = 0; i < items.Count; i++)
                        {
                            denomArray[i] = items[i].denom;
                            
                            qtyArray[i] = items[i].qty;
                            

                        }

                        cIIF.CashOUt("SGD", denomArray, qtyArray);

                    }

                    //**2024-05-31****
                    Console.WriteLine(sData);

                    Console.WriteLine(Denom);

                    // Writes back to client
                    //**2024-05-31****
                    writer.WriteLine($"Server Echo: {sData}");
                    writer.Flush();
                }
                catch
                {
                    bClientConnected = false;
                    reader.Close();
                    client.Close();
                }
            }
        }

        private void LstDenom(string msg)
        {
            string input = msg;

            // Extract JSON part from the input string
            int startIndex = input.IndexOf('[');
            int endIndex = input.LastIndexOf(']');
            string jsonPart = input.Substring(startIndex, endIndex - startIndex + 1);

            // Deserialize JSON to list of Item objects
            List<Item> items = JsonConvert.DeserializeObject<List<Item>>(jsonPart);

            // Sort the items by denom value
            List<Item> sortedItems = items.OrderBy(item => item.denom).ToList();

            // Serialize sorted list back to JSON
            string sortedJson = JsonConvert.SerializeObject(sortedItems);

            // Display the result in the output TextBox
            Denom = sortedJson;
        }



        /*private void septext(string msg)
        {
            {
                // Your input string
                //string input = "sale(100)";
                string input = msg;

                // Find the position of '(' in the string
                int position = input.IndexOf('(');

                // Extract the substring before '(' for the first variable
                string beforeParenthesis = input.Substring(0, position);

                // Extract the substring after '(' and remove ')' for the second variable, then convert to int
                int afterParenthesis = int.Parse(input.Substring(position + 1, input.Length - position - 2));

                // Display the results
                //Console.WriteLine("String before '(': " + beforeParenthesis);
                //Console.WriteLine("Integer after '(': " + afterParenthesis);

                CIcmd = beforeParenthesis;

                Amnt = afterParenthesis.ToString();
            }
        }*/

        private string septext(string msg)
        {
            {
                // Your input string
                //string input = "sale(100)";
                string input = msg;

                // Find the position of '(' in the string
                int position = input.IndexOf('(');

                // Extract the substring before '(' for the first variable
                string beforeParenthesis = input.Substring(0, position);

                // Extract the substring after '(' and remove ')' for the second variable, then convert to int
                int afterParenthesis = int.Parse(input.Substring(position + 1, input.Length - position - 2));

                // Display the results
                //Console.WriteLine("String before '(': " + beforeParenthesis);
                //Console.WriteLine("Integer after '(': " + afterParenthesis);

                CIcmd = beforeParenthesis;

                return afterParenthesis.ToString();
            }
        }

        static void Main(string[] args)
        {
            TcpChatServer server = new TcpChatServer(8888);

            //opencback();

            
        }

        private void opencback()
        {
           // cIIF.ChangeCall += new CIIF.ChangeEventHandler(ChangeCallBack);
        }

        

        void ChangeCallBack(object sender, ChangeCallback e)
        {
            //txtCashIn.Text = e.CashinDenom;

            //txtChange.Text = e.DispenseDenom;

            //Console.WriteLine(e.CashinDenom);

            //Console.WriteLine(e.DispenseDenom);


        }


    }
}
