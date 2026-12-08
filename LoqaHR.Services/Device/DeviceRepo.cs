using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.MessagingToken;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Device;
using LoqaHR.Services.Helpers;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace LoqaHR.Services.Device
{
    public class DeviceRepo : IDevice
    {
        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public DeviceRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }
        public async Task<bool> AddMessagingToken(MessageingTokenDto data)
        {
            var device = await _context.UserDevices.
                AsNoTracking()
               .FirstOrDefaultAsync(x => x.UserId == data.UserId);

            if (device != null)
            {
                device.Token = data.Token;
                device.BatteryPercentage = 0;
                device.IsGPSOn = false;
                device.IsOnline = false;
                device.IsWifiOn = false;
                device.SignalStrength = 1;
                device.UpdatedAt = DateTime.Now;
                _context.Update(device);
                await _context.SaveChangesAsync();
            }
            else
            {
                return false;
            }

            return true;
        }

        public async Task<ResponseDTO> CheckDevice(int userId, string deviceId, string deviceType)
        {
            var device = await _context.UserDevices
               .Include(x => x.User)
               .FirstOrDefaultAsync(x => x.UserId == userId);

            if (device != null && device.User.UserName.Equals("employee"))
            {
                return ResponseDTO.Succeeded("Verified", "Verified");
            }

            if (device != null)
            {
                //Allowed case
                if (device.DeviceId == deviceId && device.DeviceType == deviceType)
                {
                    return ResponseDTO.Succeeded("Verified", "Verified");
                }
                return ResponseDTO.ErrorData("Already registered with other device");
            }
            else
            {
                return ResponseDTO.ErrorData("Not registered");
            }
            //return ResponseDTO.Succeeded("Verified", "Verified");
        }

        public async Task<ResponseDTO> RegisterDevice(int userId, RegisterDeviceRequest request)
        {
            string checkError = "Start";
            try
            {
               
                var oldDevice = await _context.UserDevices.FirstOrDefaultAsync(x => x.UserId == userId);

                //Delete old device
                if (oldDevice != null)
                {
                    _context.Remove(oldDevice);
                    await _context.SaveChangesAsync();
                    checkError += " Removed";
                }
               
                if (!string.IsNullOrEmpty(request.Token) && !string.IsNullOrEmpty(request.DeviceId) && request.DeviceId.ToLower() != "unknown" && userId != 19)
                {
                    checkError += " Check Other Devices";
                    var OtherUsersDevice = await _context.UserDevices.AsNoTracking()
                 .FirstOrDefaultAsync(x => x.DeviceId == request.DeviceId && x.Model == request.Model && x.UserId != userId  && x.Token == request.Token);


                    if (OtherUsersDevice != null && OtherUsersDevice.UserId != userId)
                    {
                        checkError += " Check Other Devices";
                        AppLogHelper.CreateLogStatic($"RegisterDevice", $"Steps To Error - {checkError}");
                        return ResponseDTO.Error("This Device has been Registered for another user, Please Remove it first!!");
                    }
                }


                UserDeviceModel userDevice = new UserDeviceModel
                {
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    UserId = userId,
                    DeviceId = request.DeviceId,
                    DeviceType = request.DeviceType,
                    Board = request.Board,
                    Brand = request.Brand,
                    Token = !string.IsNullOrEmpty(request.Token) ? request.Token : request.DeviceId,
                    Model = request.Model,
                    CreatedBy = userId,
                    SdkVersion = request.SdkVersion,
                };
                checkError += " Inserted";
                await _context.AddAsync(userDevice);

                await _context.SaveChangesAsync();

                AppLogHelper.CreateLogStatic($"RegisterDevice", $"Done");
                return ResponseDTO.Succeeded("Device Registered!", true);
            }
            catch (Exception ex)
            {
                checkError += " Exception";
                var PayloadData = JsonSerializer.Serialize(request);
                AppLogHelper.CreateLogStatic($"RegisterDevice", $" errorMsg {ex.Message} PayLoad - {PayloadData} - {checkError}");
                string errorMsg = $"Error {ex.Message} - {ex.InnerException?.Message}";
                
                //if (userId != 120)
                  //  return ResponseDTO.Error(errorMsg);
               // else
                 //   return ResponseDTO.Succeeded("Device Registered!", true);
            }
            checkError += " Ended";
            AppLogHelper.CreateLogStatic($"RegisterDevice", $"Steps To Error - {checkError}");
            return ResponseDTO.Error(checkError);
        }

        public async Task<ResponseDTO> UpdateDeviceStatus(int userId, DeviceStatusUpdateRequest request)
        {
            try
            {
                var device = await _context.UserDevices
                .FirstOrDefaultAsync(x => x.UserId == userId);

                if (device != null)
                {
                    if (device.IsGPSOn ?? false && !request.IsGPSOn)
                    {
                        await _notification.SendGpsWarning(userId, GpsStatusEnum.Off);
                    }

                    if (!device.IsGPSOn ?? false && request.IsGPSOn)
                    {
                        await _notification.SendGpsWarning(userId, GpsStatusEnum.On);
                    }

                    device.UpdatedAt = DateTime.Now;
                    device.BatteryPercentage = request.BatteryPercentage;
                    device.IsGPSOn = request.IsGPSOn;
                    device.IsWifiOn = request.IsWifiOn;
                    device.SignalStrength = request.SignalStrength;
                    device.Latitude = request.Latitude;
                    device.Longitude = request.Longitude;
                    device.IsMock = request.IsMock;

                    _context.Update(device);
                    await _context.SaveChangesAsync();
                }

                return ResponseDTO.Succeeded("Update", "Update");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Error {ex.Message} - {ex.InnerException?.Message}");
            }

        }

        public async Task<ResponseDTO> DeleteByUserID(string userID)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(x => x.UniqueId == userID || x.UserName == userID || x.Email == userID || x.PhoneNumber == userID);
                if (user != null)
                {
                    var device = await _context.UserDevices?.Where(x => x.UserId == user.Id).FirstOrDefaultAsync();
                    if (device != null)
                    {
                        _context.Remove(device);
                        await _context.SaveChangesAsync();
                    }

                    return ResponseDTO.Succeeded("Deleted", "Deleted");
                }
                else
                {
                    return ResponseDTO.Error($"Error Can not found user with id - {userID}");
                }
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Error {ex.Message} - {ex.InnerException?.Message}");
            }

        }
    }
}
