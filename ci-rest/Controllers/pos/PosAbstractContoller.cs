using Microsoft.AspNetCore.Mvc;
using MyApi.Model;
using MyApi.Utils;
using MyApi.DTO;

using Culculation;

namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/pos")]
    public abstract class AbstractPosController : ControllerBase
    {
        protected readonly ApplicationDbContext _context;

        protected readonly Dictionary<string, TransPrefixEntry> _transPrefix;

        protected readonly bool _isWithMachine;

        protected readonly Class1 _mathService;

        protected readonly ValidationUtils _wipUtil;
        
        protected readonly InventoryUtils _invUtil;

        public AbstractPosController(ApplicationDbContext context,IConfiguration configuration)
        {
            try{
            _context = context;
            
            _isWithMachine = configuration.GetValue<bool>("MachineSetting:withMachine") == true;
            
            _transPrefix = configuration.GetSection("TransPrefix").Get<Dictionary<string, TransPrefixEntry>>()
                      ?? throw new ArgumentNullException(nameof(configuration));

            _wipUtil = new ValidationUtils(context);
            _invUtil = new InventoryUtils(context,configuration);
            
            if (_isWithMachine)
            {
                _mathService = new Class1();
            }
            }catch(Exception ex)
            {
                // Log the error message to the console
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            }
        }

        protected DenominationDTO[] CalculateDenominations(double amount, Dictionary<string, int> inventory)
        {
            // Implement the logic to calculate denominations from the amount and inventory
            var result = new List<DenominationDTO>();
            foreach (var denom in inventory.OrderByDescending(x => float.Parse(x.Key)))
            {
                int qty = (int)Math.Min(amount / float.Parse(denom.Key), denom.Value);
                if (qty > 0)
                {
                    result.Add(new DenominationDTO { Denom = denom.Key, Qty = qty });
                    amount -= qty * float.Parse(denom.Key);
                }
                if (amount <= 0)
                    break;
            }

            return amount > 0 ? null : result.ToArray(); // If amount remains, not enough cash to dispense
        }
    }
}