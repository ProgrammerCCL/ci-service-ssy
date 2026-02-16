using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Model;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Culculation;
//using CIInterface;
//using POS_WIP;


namespace MyApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // -> /api/machineRequests

    public class MachineRequestsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private readonly Class1 _mathService = new Class1();

        //private readonly WIP _wip = new WIP();

        public MachineRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

                
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MachineRequest>>> GetMachineRequests()
        {
            return await _context.MachineRequests.ToListAsync();
        }

        
        // GET: api/Items/5
        [HttpGet("{id}")]
        public async Task<ActionResult<MachineRequest>> GetMachineRequest(int id)
        {
            var MachineRequest = await _context.MachineRequests.FindAsync(id);

            if (MachineRequest == null)
            {
                return NotFound();
            }

            return MachineRequest;
        }


        [HttpPost]
        public async Task<ActionResult<MachineRequest>> PostMachineRequest(MachineRequest MachineRequests)
        {
            string messageToSend;
            // Check if there is an existing record with Cancel_Request = 0 and Status = "WIP"
            var existingRecord = await _context.MachineRequests
                .AnyAsync(mr => mr.Cancel_Request == false && mr.Status == "WIP");
            if (existingRecord)
            {
                //return Conflict("A record with Cancel_Request = 0 and Status = 'WIP' already exists.");
                return Conflict("The Machine Status = Work in Process");
            }
            _context.MachineRequests.Add(MachineRequests);
            await _context.SaveChangesAsync();
            if(MachineRequests.Request == "Reset")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "Reset";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "UnLocknote")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "UnLocknote";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "UnLockcoin")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "UnLockcoin";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "Sale")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "sale("+MachineRequests.Amount.ToString()+")";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "Replenis")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "Replenis";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "CashOut")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "CashOut("+MachineRequests.Denom+")";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "Collect")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "Collect("+MachineRequests.Denom+")";
                _mathService.SendMessage(messageToSend);
            }
            if(MachineRequests.Request == "GetInventory")
            {
                _mathService.SendMessage("ID("+MachineRequests.ID+")");
                messageToSend = "GetInventory";
                _mathService.SendMessage(messageToSend);
            }
            return CreatedAtAction("GetMachineRequest", new { id = MachineRequests.ID }, MachineRequests);
        }
       

        //[HttpPut("{id}/cancel")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCancelRequest(int id, bool cancelRequest)
        {
        // Retrieve the existing entity from the database
            var machineRequest = await _context.MachineRequests.FindAsync(id);

            if (machineRequest == null)
            {
                return NotFound();
            }

            // Update the Cancel_Request property
            machineRequest.Cancel_Request = cancelRequest;

            // Mark the entity as modified
            _context.Entry(machineRequest).Property(m => m.Cancel_Request).IsModified = true;

            try
            {
                // Save the changes
                await _context.SaveChangesAsync();

                // Optionally, send a message or perform any other actions
                _mathService.SendMessage("cancelsale");
            }
            catch (DbUpdateConcurrencyException)
            {
            if (!_context.MachineRequests.Any(e => e.ID == id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
        }

        [HttpPut("{id}/request")]
        //[HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransactionRequest(int id, MachineRequestUpdateRequestDto updateDto)
        {
            var transaction = await _context.MachineRequests.FindAsync(id);
            if (transaction == null)
            {
                return NotFound();
            }

            transaction.Request = updateDto.Request;

            _context.Entry(transaction).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();

                _mathService.SendMessage("Replenis_End");
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!TransactionExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        private bool TransactionExists(int id)
        {
            return _context.MachineRequests.Any(e => e.ID == id);
        }

        
    }
}