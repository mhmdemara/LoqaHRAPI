using DocumentFormat.OpenXml.Wordprocessing;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.MessagingToken;
using LoqaHR.Dtos.Device;
using LoqaHR.Services.Device;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Helpers;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace LoqaHRAPI.Controllers
{
    [Authorize, ApiController]
    public class DeviceController : BaseController
    {
        private readonly IDevice _deviceRepo;

        public DeviceController(IDevice deviceRepo)
        {
            _deviceRepo = deviceRepo;
        }


        [HttpPost(APIRoutes.Device.MessagingToken)]
        public async Task<IActionResult> MessagingToken([FromBody] MessagingTokenRequest request)
        {
            if (string.IsNullOrEmpty(request.DeviceType))
                return BadRequest("Device Type is required");

            if (string.IsNullOrEmpty(request.Token))
                return BadRequest("Token is required");

            MessageingTokenDto messageToken = new MessageingTokenDto
            {
                Token = request.Token,
                DeviceType = request.DeviceType,
                UserId = HttpContext.GetUserId()
            };

            var result = await _deviceRepo.AddMessagingToken(messageToken);
            if (!result) return BadRequest("Unable to add token");


            var _result = ResponseDTO.Succeeded("Updated", result);
            return Ok(_result);

        }

        [HttpGet(APIRoutes.Device.checkDevice)]
        public async Task<IActionResult> CheckDevice(string deviceId, string deviceType)
        {
            if (string.IsNullOrEmpty(deviceId))
            {
                return BadRequest("deviceId is required");
            }

            if (string.IsNullOrEmpty(deviceType))
            {
                return BadRequest("deviceType is required");
            }

            if (!deviceType.Equals("android") && !deviceType.Equals("ios"))
            {
                return BadRequest("Invalid device type");
            }

            var result = await _deviceRepo.CheckDevice(HttpContext.GetUserId(), deviceId.Trim(), deviceType.Trim());
            if (!result.IsSuccess)
                return BadRequest(result.Message);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Device.RegisterDevice)]
        public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceRequest request)
        {
            //var PayloadData = JsonSerializer.Serialize(request);
            var userId = HttpContext.GetUserId();
            //AppLogHelper.CreateLogStatic($"RegisterDevice", $"PayLoad - {PayloadData} - Controller");
            var _result = await _deviceRepo.RegisterDevice(userId, request);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Device.UpdateDeviceStatus)]
        public async Task<IActionResult> UpdateStatus([FromBody] DeviceStatusUpdateRequest request)
        {
            var result = await _deviceRepo.UpdateDeviceStatus(HttpContext.GetUserId(), request);

            if (!result.IsSuccess) return BadRequest(result.Message);

            var _result = ResponseDTO.Succeeded("Updated", result);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Device.DeleteByUserID)]
        [Authorize(Roles = "admin,hr,ITSupport")]
        public async Task<IActionResult> DeleteByUserID([FromBody] UserDeviceDto reqDto)
        {
            var result = await _deviceRepo.DeleteByUserID(reqDto.UserID);
            return Ok(result);
        }
    }
}
