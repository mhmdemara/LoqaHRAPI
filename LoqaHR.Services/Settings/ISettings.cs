using LoqaHR.Access.Dtos;

namespace LoqaHR.Services.Settings
{
    public interface ISettings
    {
        Task<ResponseDTO> GetAppSettingsAsync();

        Task<ResponseDTO> GetAzureConfigAsync(string userEmail);
        Task<ResponseDTO> GetApplicationSettingsAsync();
    }
}
