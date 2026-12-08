using LoqaHR.Access.Dtos;
using LoqaHR.Dtos;
using LoqaHR.Dtos.Client;
using LoqaHR.Services.Customers;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers.Customers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class CustomerReceiptController : ControllerBase
    {
        private readonly ICustomerService _Srvc;

        public CustomerReceiptController(ICustomerService Srvc)
        {
            _Srvc = Srvc;
        }

        [HttpGet("GetReceiptsForWorker")]
        [ProducesResponseType(typeof(ResponseListDTO<CustomerReceiptsDTO>), 200)]
        public async Task<IActionResult> GetReceiptsForWorker()
        {
            var _result = await _Srvc.GetReceiptsForWorker(HttpContext.GetUserId());
            return Ok(_result);
        }
        [HttpGet("GetReceipts")]
        [ProducesResponseType(typeof(ResponseListDTO<CustomerReceiptsDTO>), 200)]
        public async Task<IActionResult> GetReceipts()
        {
            var _result = await _Srvc.GetReceipts();
            return Ok(_result);
        }

        [HttpGet("GetReceiptsByID/{Id}")]
        [ProducesResponseType(typeof(ResponseListDTO<CustomerReceiptsDTO>), 200)]
        public async Task<IActionResult> GetReceiptsById(int Id)
        {
            var _result = await _Srvc.GetReceiptsByID(Id);
            return Ok(_result);
        }

        [HttpGet("GetMethodOfPayment")]
        [ProducesResponseType(typeof(ResponseListDTO<DropDownListDto>), 200)]
        public async Task<IActionResult> GetMethodOfPayment()
        {
            var _result = await _Srvc.GetMethodOfPayment();
            return Ok(_result);
        }
        [HttpPost("CreateReceipts")]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> CreateReceipts([FromBody] CreateCustomerReceipts request)
        {
            var result = await _Srvc.CreateReceipts(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost("UpdateReceipts")]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> UpdateReceipts([FromBody] UpdateCustomerReceipts request)
        {
            var result = await _Srvc.UpdateReceipts(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost("DeleteRequest")]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            var result = await _Srvc.DeleteRequest(id);
            return Ok(result);
        }
    }
}
