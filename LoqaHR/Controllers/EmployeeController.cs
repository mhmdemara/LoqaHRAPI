using LoqaHR.Core.Restriction;
using LoqaHR.Access;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.ViewModels.Device;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using LoqaHR.Services.EmailSender;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using IHostingEnvironment = Microsoft.AspNetCore.Hosting.IHostingEnvironment;
using LoqaHR.Services.Employee;
using static LoqaHRAPI.Routes.APIRoutes;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Access.Models.Attendance;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class EmployeeController : BaseController
    {
        private readonly AppDbContext _context;
        private readonly IAppEmailSender emailSender;
        private readonly UserManager<AppUser> _userManager;

        protected readonly IEmployeeService EmpSrvs;
        private readonly ITenant _tenant;
        private readonly IRestriction _restriction;
        private readonly IHostingEnvironment _hostingEnvironment;

        private class Location
        {
            public string Text { get; set; }

            public decimal Latitude { get; set; }

            public decimal Longitude { get; set; }
        }
        public EmployeeController(AppDbContext context,
            UserManager<AppUser> userManager,
            IEmployeeService _EmpSrvs,
            ITenant tenant,
            IRestriction restriction,
            IHostingEnvironment hostingEnvironment, IAppEmailSender _emailSender)
        {
            _context = context;
            _userManager = userManager;
            _tenant = tenant;
            _restriction = restriction;
            _hostingEnvironment = hostingEnvironment;
            emailSender = _emailSender;
            EmpSrvs = _EmpSrvs;
        }

        [HttpGet(APIRoutes.EmployeeRoute.GetAll)]
        [Authorize(Roles = "admin,hr,HISAPI")]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilterDto _serch)
        {
            var _result = await EmpSrvs.GetAllEmp(_serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.EmployeeRoute.GetDropDownList)]
        public async Task<IActionResult> GetDropDownList([FromQuery] string? _serch)
        {
            var _result = await EmpSrvs.GetDropDownList(_serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.EmployeeRoute.GetMyTeam)]
        public async Task<IActionResult> GetEmployeeTeam([FromQuery] BaseFilterDto _serch)
        {
            var UserId = HttpContext.GetUserId();
            var _result = await EmpSrvs.GetEmployeeTeam(UserId,_serch);
            return Ok(_result);
        }



        [HttpPost(APIRoutes.EmployeeRoute.GetUserRoles)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetUserRoles(int UserId)
        {
            var _result = await EmpSrvs.GetUserRoles(UserId);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.EmployeeRoute.SendDataEmail)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SendDataEmail()
        {
            var _result = await EmpSrvs.SendDataByEmail();
            return Ok(_result);
        }

        [HttpPost(APIRoutes.EmployeeRoute.UpdateUserRoles)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> UpdateUserRoles([FromBody] UpdateUserRoles rec)
        {
            var _result = await EmpSrvs.UpdateUserRoles(rec);
            return Ok(_result);
        }


        [HttpGet(APIRoutes.EmployeeRoute.Block)]
        [Authorize(Roles = "admin,hr,ITSupport")]
        public async Task<IActionResult> Block(int? userId, bool? isFromView)
        {
            if (userId is null) return NotFound();

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId);

            if (user == null) return NotFound();

            if (user.Status == UserStatus.Active)
            {
                user.Status = UserStatus.InActive;

            }
            else
            {
                user.Status = UserStatus.Active;
            }

            _context.Update(user);
            await _context.SaveChangesAsync();
            return Ok(ResponseDTO.Succeeded("Updated", user));
        }


        [HttpGet(APIRoutes.EmployeeRoute.GetByID)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetByID(int? userId)
        {
            if (userId is null) return NotFound();

            var user = await _context.Users
                .Where(x => x.Id == userId)
                .Include(x => x.Team)
                //.Include(x => x.Schedule)
                .Include(x => x.UserDevice)
                .Select(x => new EmpVM
                {
                    Id = x.Id,
                    UserName = x.UserName,
                    FirstName = x.FirstName,
                    LastName = x.LastName,
                    Email = x.Email,
                    PhoneNumber = x.PhoneNumber,
                    BaseSalary = x.BaseSalary.HasValue ? x.BaseSalary.Value : 0,
                    AlternatePhoneNumber = x.AlternatePhoneNumber,
                    Dob = x.DateOfJoining.HasValue ? x.DateOfJoining.Value.ToString("dd/MM/yyyy") : "",
                    DateOfJoining = x.DateOfJoining.HasValue ? x.DateOfJoining.Value.ToString("dd/MM/yyyy") : "",
                    Gender = x.Gender,
                    ParentId = x.ParentId,
                    Status = x.Status,
                    TeamId = x.TeamId,
                    Address = x.Address,
                    AvailableLeaveCount = x.AvailableLeaveCount,
                    ImgUrl = x.ImgUrl,
                    PrimarySalesTarget = x.PrimarySalesTarget != null ? x.PrimarySalesTarget : 0,
                    SecondarySalesTarget = x.SecondarySalesTarget != null ? x.SecondarySalesTarget : 0,
                    Designation = x.Designation,
                    UniqueId = x.UniqueId,
                    ScheduleId = 0,//x.ScheduleId,
                    Schedule = null, //x.Schedule.Title,
                    TeamName = x.Team.Name,
                    Device = x.UserDevice != null ? new DeviceVM
                    {
                        Address = x.UserDevice.Address,
                        BatteryPercentage = x.UserDevice.BatteryPercentage ?? 1,
                        Board = x.UserDevice.Board,
                        Brand = x.UserDevice.Brand,
                        DeviceId = x.UserDevice.DeviceId,
                        DeviceType = x.UserDevice.DeviceType,
                        Model = x.UserDevice.Model,
                        IsGPSOn = x.UserDevice.IsGPSOn ?? false ,
                        LastUpdatedOn = x.UserDevice.UpdatedAt,
                        SdkVersion = x.UserDevice.SdkVersion,
                        Latitude = x.UserDevice.Latitude,
                        Longitude = x.UserDevice.Longitude
                    } : null
                })
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (user == null) return NotFound();

            var parentName = await _context.Users
                .Where(x => x.Id == user.ParentId)
                .Select(x => x.UserName)
                .FirstOrDefaultAsync();

            user.ParentName = parentName != null ? parentName : "";


            var _result = ResponseDTO.Succeeded(_data: user);
            return Ok(_result);
        }



        [HttpGet(APIRoutes.EmployeeRoute.GetLocations)]
        public async Task<IActionResult> GetLocations(int id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.Id == id);

            if (user == null) return NotFound();

            List<Location> locations = new List<Location>();
            var attendance = await _context.Attendances
                .Where(x => x.CreatedAt.Date == DateTime.Now.Date && x.EmployeeId == user.Id)
                .Include(x => x.Trackings)
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (attendance == null || attendance.Trackings.Count() <= 0) return NotFound();

            foreach (var item in attendance.Trackings)
            {
                string type = "";
                switch (item.Type)
                {
                    case TrackingTypeEnum.CheckedIn:
                        type = "Check In";
                        break;
                    case TrackingTypeEnum.Travelling:
                        type = "Travelling";
                        break;
                    case TrackingTypeEnum.Still:
                        type = "Still";
                        break;
                    case TrackingTypeEnum.CheckedOut:
                        type = "Check Out";
                        break;
                    case TrackingTypeEnum.AutoCheckedOut:
                        type = "Auto Check Out";
                        break;
                    default:
                        break;
                }
                locations.Add(new Location
                {
                    Text = $"{type} ({item.CreatedAt.ToString("hh:mm tt")})",
                    Latitude = item.Latitude,
                    Longitude = item.Longitude
                });
            }
            var _result = ResponseDTO.Succeeded(_data: locations);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.EmployeeRoute.CreateFromERP)]
        public async Task<IActionResult> CreateFromERP([FromBody] CreateUpdateEmployee vm)
        {
            var userId = HttpContext.GetUserId();

            if (userId == null) return Ok(ResponseDTO.Error("Can Not found UserID"));

            var result = await EmpSrvs.CreateRequest(userId, vm);
            return Ok(result);
        }


        [HttpPost(APIRoutes.EmployeeRoute.CreateNew)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Create([FromForm] CreateUpdateEmployeeVM vm)
        {

            vm.UserName = vm.UserName.Trim();
            vm.Email = vm.Email.Trim();
            vm.PhoneNumber = vm.PhoneNumber.Trim();

            if (await _context.Users.AnyAsync(x => x.PhoneNumber.ToLower() == vm.PhoneNumber.ToLower() || x.UserName.ToLower() == vm.UserName.ToLower() || x.Email.ToLower() == vm.Email.ToLower()))
            {
                return Ok(ResponseDTO.Error("User is already exists"));
            }

            var userId = HttpContext.GetUserId();

            if (userId == null) return Ok(ResponseDTO.Error("Can Not found UserID"));

            AppUser user = new AppUser
            {
                UserName = vm.UserName,
                NormalizedUserName = vm.UserName.ToUpper(),
                FirstName = vm.FirstName ?? "",
                LastName = vm.LastName ?? "",
                PhoneNumber = vm.PhoneNumber,
                UniqueId = vm.UniqueId,
                Address = vm.Address,
                AlternatePhoneNumber = vm.AlternateNumber,
                BaseSalary = vm.BaseSalary,
                CreatedBy = Convert.ToInt32(userId),
                DateOfJoining = vm.DateOfJoin,
                Designation = vm.Designation ?? "",
                //Dob = vm.Dob,
                Email = vm.Email,
                NormalizedEmail = vm.Email.ToUpper(),
                Gender = vm.Gender,
                ParentId = vm.ParentId,
                JobName = vm.JobName,
                TeamId = vm.TeamId,
                //ScheduleId = vm.ScheduleId,
                LeaveTypeId = vm.LeaveTypeId,
                PrimarySalesTarget = vm.PrimarySalesTarget,
                SecondarySalesTarget = vm.SecondarySalesTarget,
                AvailableLeaveCount = vm.AvailableLeaveCount != null ? (int)vm.AvailableLeaveCount : 0,
                TenantId = _tenant.SetDefualtTenant(),
                ImgUrl = vm.File != null ? await SaveProfilePicture(vm.UserName, vm.File) : null,
            };

            try
            {
                var result = await _userManager.CreateAsync(user, vm.ConfirmPassword);
                if (result.Succeeded)
                {
                    string _MSG = "";
                    await _userManager.AddToRoleAsync(user, UserRoles.Employee);

                    _MSG += $"Dear <b>{user.FirstName}</b> <br />your account has been created.<br /> Please download Hala Meena Application from the below Link";
                    _MSG += $"<br /><b>For Android</b> use this <a href=\"https://play.google.com/store/apps/details?id=com.technology.employeeapp\">Link</a>";
                    _MSG += $"<br /><b>For IOS</b> use this <a href=\"https://apps.apple.com/us/app/meena-self-service/id6749280500/\">Link</a>";
                    _MSG += $"<br /><br /><br />Your User Name is <b>{user.UserName}</b>";
                    _MSG += $"<br />Your password is <b>{vm.Password}</b>";
                    await emailSender.SendEmailAsync(user.Email, "New User Account In Hala Meena", _MSG , "",true);
                }
                else
                {
                    string errors = "";
                    foreach (var error in result.Errors)
                    {
                        errors += "Code:" + error.Code + "\n Description:" + error.Description + "\n";
                    }

                    return Ok(ResponseDTO.Error(errors));
                }

                return Ok(ResponseDTO.Succeeded("Employee successfully added", user));
            }
            catch (Exception ex)
            {
                return Ok(ResponseDTO.Error($"Unable to create employee {ex.Message} - {ex.InnerException?.Message}"));
            }
        }

        private async Task<string> SaveProfilePicture(string userName, IFormFile file)
        {
            string folderName = "Upload/Profile/";
            string webRootPath = _hostingEnvironment.WebRootPath;
            string newPath = System.IO.Path.Combine(webRootPath, folderName);
            if (!Directory.Exists(newPath))
            {
                Directory.CreateDirectory(newPath);
            }
            string extention = Path.GetExtension(file.FileName);
            string fileName = userName + DateTime.Now.Ticks + extention;
            string fullPath = Path.Combine(newPath, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }
            return folderName + fileName;
        }


        [HttpPost(APIRoutes.EmployeeRoute.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Edit([FromForm] UpdateEmployeeVM vm)
        {
            if (await _context.Users.AnyAsync(x => x.UserName.ToLower() == vm.UserName.ToLower().Trim() && x.Id != vm.Id))
            {
                return Ok(ResponseDTO.Error("User name already exists"));
            }

            if (await _context.Users.AnyAsync(x => x.PhoneNumber.ToLower() == vm.PhoneNumber.ToLower().Trim() && x.Id != vm.Id))
            {
                return Ok(ResponseDTO.Error("Phone number already exists"));
            }

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == vm.Id);
            user.UserName = vm.UserName.Trim().ToLower();
            user.NormalizedUserName = vm.UserName.Trim().ToUpper();
            user.FirstName = vm.FirstName;
            user.LastName = vm.LastName;
            user.PhoneNumber = vm.PhoneNumber;
            user.UniqueId = vm.UniqueId;
            user.Address = vm.Address;
            user.PrimaryColor = "#E5E5E5";
            user.SecondaryColor = "#3E2D95";
            user.AlternatePhoneNumber = vm.AlternateNumber;
            user.BaseSalary = vm.BaseSalary;
            user.DateOfJoining = vm.DateOfJoin;
            user.Designation = vm.Designation;
            //user.Dob = vm.Dob;
            user.Email = vm.Email.Trim().ToLower();
            user.NormalizedEmail = vm.Email.ToUpper();
            user.Gender = vm.Gender;
            user.JobName = vm.JobName;
            user.LeaveTypeId = vm.LeaveTypeId;
            user.ParentId = vm.ParentId;
            user.TeamId = vm.TeamId;
            //user.ScheduleId = vm.ScheduleId;
            user.PrimarySalesTarget = vm.PrimarySalesTarget;
            user.SecondarySalesTarget = vm.SecondarySalesTarget;
            user.AvailableLeaveCount = vm.AvailableLeaveCount;

            if (vm.File != null)
            {
                user.ImgUrl = await SaveProfilePicture(vm.UserName, vm.File);
            }


            try
            {
                _context.Update(user);
                await _context.SaveChangesAsync();
                var _result = ResponseDTO.Succeeded("Employee successfully updated", _data: user);
                return Ok(_result);
            }
            catch (Exception)
            {
                return Ok(ResponseDTO.Error("Unable to update employee"));
            }


        }


        [HttpPost(APIRoutes.EmployeeRoute.UpdateProfile)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateEmployeePhone vm)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.UserName == vm.UserName || x.UniqueId == vm.UserName || x.Email == vm.UserName);
            if (user != null)
            {
                user.PhoneNumber = vm.PhoneNumber;
                user.AlternatePhoneNumber = vm.PhoneNumber;

                try
                {
                    _context.Update(user);
                    await _context.SaveChangesAsync();
                    var _result = ResponseDTO.Succeeded("Employee successfully updated", _data: user);
                    return Ok(_result);
                }
                catch (Exception)
                {
                    return Ok(ResponseDTO.Error("Unable to update employee"));
                }
            }
            return Ok(ResponseDTO.Error("Can Not found this Employee!!!"));
        }

        [HttpPost(APIRoutes.EmployeeRoute.UpdateUserData)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> UpdateUserData([FromBody] UpdateEmployeeData userData)
        {
            var userIdList = await EmpSrvs.UpdateUserFromERP(userData);
            return Ok(userIdList);
        }

        [HttpPost(APIRoutes.EmployeeRoute.UpdateUserManager)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> UpdateUserManagers([FromBody] List<UpdateEmployeeManager> vm)
        {
            var userIdList = vm.Select(x => x.UserId).ToList();

            try
            {
                // Load users once
                var users = await _context.Users
                    .Where(u => userIdList.Contains(u.Id))
                    .ToListAsync();

                // Create lookup for fast access
                var vmLookup = vm.ToDictionary(x => x.UserId, x => x.ManagerId);

                foreach (var user in users)
                {
                    if (user.ParentId != 0 && vmLookup.TryGetValue(user.Id, out var managerId))
                    {
                        user.ParentId = managerId;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(ResponseDTO.Succeeded("Employee successfully updated", _data: users));
            }
            catch (Exception ex)
            {
                // 🔴 log exception here
                return Ok(ResponseDTO.Error("Unable to update employee"));
            }
        }

        [HttpGet(APIRoutes.EmployeeRoute.GetManagers)]
        public async Task<IActionResult> GetManagersSelectList()
        {
            var managers = await _userManager
                .GetUsersInRoleAsync(UserRoles.Manager);

            var selectList = managers.Where(x => x.TenantId == _tenant.SetDefualtTenant())
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.GetFullName()
                }).ToList();

            var _result = ResponseDTO.Succeeded("Employee successfully updated", _data: selectList);
            return Ok(_result);
        }


    }
}
