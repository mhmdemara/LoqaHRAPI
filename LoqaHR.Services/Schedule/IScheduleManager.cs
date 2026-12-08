using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.Schedule;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Schedule;
using LoqaHR.Dtos.ViewModels;

namespace LoqaHR.Services.Schedule
{
    public interface IScheduleManager
    {
        Task<ScheduleModel> AddSeederSchedule(ScheduleModel data);
        Task<ResponseDTO> GetSchedules(ShiftFilter _serch);
        Task<ResponseDTO> CreateSchedule(CreateScheduleRequest data);
        Task<ResponseDTO> CreateDefualtSchedule(AppUser userData);
        Task<ResponseDTO> UpdateRequest(int id, UpdateScheduleRequest scheduleModel);
        Task<ScheduleDto> GetScheduleById(int? scheduleId);
        Task<ResponseDTO> GetScheduleDetailsById(int? scheduleId);
        Task<ScheduleDto> GetUserSchedule(int UserId);
       
    }
}
