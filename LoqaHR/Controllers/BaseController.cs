using LoqaHR.Access.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace LoqaHRAPI.Controllers
{
    public class BaseController : Controller
    {
        public override BadRequestObjectResult BadRequest([ActionResultObjectValue] object? value)
        {
            var response = new ResponseDTO
            {
                IsSuccess = false,
                Message = ResponseStatus.error.ToString(),
                StatusCode = 400,
                //Status = ResponseStatus.error,
                Data = value
            };
            return base.BadRequest(response);
        }


        public override OkObjectResult Ok([ActionResultObjectValue] object? value)
        {
            /*var _result = JsonSerializer.Deserialize<ResponseDTO>(value.ToString());
            if (_result != null && _result.IsSuccess == false)
            {
                return base.Ok(_result);
            }
            var response = new ResponseDTO
            {
                IsSuccess = true,
                Message = "success",
                StatusCode = 200,
                //Status = ResponseStatus.success,
                Data = value
            };
            */
            return base.Ok(value);
        }


        public override UnauthorizedObjectResult Unauthorized([ActionResultObjectValue] object? value)
        {
            var response = new ResponseDTO
            {
                IsSuccess = false,
                Message = ResponseStatus.error.ToString(),
                StatusCode = 401,
                //Status = ResponseStatus.error,
                Data = value
            };
            return base.Unauthorized(response);
        }

    }
}
