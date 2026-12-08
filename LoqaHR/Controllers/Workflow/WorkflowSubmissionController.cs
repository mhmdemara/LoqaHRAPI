using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Leave;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.ReviewBalances;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHRAPI.Controllers.Workflow
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class WorkflowSubmissionController : BaseController
    {
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly AppDbContext _db;
        private readonly IReviewBalances _balance;
        private readonly INotification _notification;
        public WorkflowSubmissionController(IWorkflowEngineService engine, AppDbContext db, IReviewBalances balance, INotification notification)
        {
            _workflowEngine = engine;
            _db = db;
            _balance = balance;
            _notification = notification;
        }

        [HttpPost("leave-request")]
        public async Task<IActionResult> SubmitLeave(CreateLeaveRequest request)
        {
            try
            {
                var userId = HttpContext.GetUserId();
                DateTime _startDate = DateTime.ParseExact(request.FromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                DateTime _EndDate = DateTime.ParseExact(request.ToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);

                var checkVacation = _db.LeaveRequests
                    .Any(v => v.FromDate >= _startDate && v.FromDate <= _EndDate ||
                              v.ToDate >= _startDate && v.ToDate <= _EndDate);

                if (checkVacation)
                {
                    return BadRequest(ResponseDTO.Error("You have Leave Request in the same dates"));
                }

                var user = await _db.Users.FirstOrDefaultAsync(c => c.Id == userId);
                //  var vacBalance = await _balance.GetVacationBalanceDays(user, request.LeaveType);
                var vacBalance = 10;
                if (vacBalance < 0)
                {
                    return BadRequest(ResponseDTO.Error($"You have only {vacBalance} Days Balance!!"));
                }

                var leaveRequest = new LeaveRequestModel
                {
                    UserId = userId,
                    FromDate = _startDate,
                    ToDate = _EndDate,
                    LeaveTypeId = request.LeaveType,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                };

                await _db.AddAsync(leaveRequest);
                await _db.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync("LeaveRequests", leaveRequest.Id, userId, null);
                await _notification.SendPushNotification(userId, "Leave request is submitted by", NotiTypeEnum.Leave); // remember to update 
                return Ok(ResponseDTO.Succeeded("Leave request submitted", leaveRequest));

            }
            catch (Exception ex)
            {
                return BadRequest(ResponseDTO.Error($"{ex.Message} {ex.StackTrace}"));
            }

        }

    }

}
