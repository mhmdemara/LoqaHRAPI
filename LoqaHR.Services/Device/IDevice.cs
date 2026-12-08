using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.MessagingToken;
using LoqaHR.Dtos.Device;

namespace LoqaHR.Services.Device
{
    public interface IDevice
    {
        Task<ResponseDTO> RegisterDevice(int userId, RegisterDeviceRequest request);

        Task<ResponseDTO> CheckDevice(int userId, string deviceId, string deviceType);

        Task<ResponseDTO> UpdateDeviceStatus(int userId, DeviceStatusUpdateRequest request);

        Task<ResponseDTO> DeleteByUserID(string userID);

        Task<bool> AddMessagingToken(MessageingTokenDto data);
    }
}
