using LoqaHR.Access;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Services.Branch;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Helpers;
using LoqaHR.Services.Schedule;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;

namespace LoqaHR.Services.Employee
{
    public class EmployeeService : IEmployeeService
    {
        private readonly AppDbContext _context;
        protected readonly IHttpContextAccessor httpContext;
        private readonly IAppEmailSender emailSender;

        private readonly ILogger _loger;
        private readonly IScheduleManager _ScdlSrvs;
        private readonly ITenant _tenant;
        private readonly UserManager<AppUser> _userManager;
        public EmployeeService(AppDbContext context,
            UserManager<AppUser> userManager,
            ITenant tenant, IAppEmailSender _emailSender,
            IScheduleManager ScdlSrvs, IBranchService branchService, ILogger loger)
        {
            _context = context;

            _tenant = tenant;
            _userManager = userManager;
            emailSender = _emailSender;
            _ScdlSrvs = ScdlSrvs;
            _loger = loger;
        }
        public async Task<ResponseDTO> CreateRequest(int userId, CreateUpdateEmployee vm)
        {
            try
            {
                string MsgResult = "";

                vm.UserName = vm.UserName.Trim().ToLower();
                vm.Email = vm.Email.Trim().ToLower();
                vm.PhoneNumber = vm.PhoneNumber.Trim();
                int UserNameLenth = vm.UserName.Length;
                if (string.IsNullOrEmpty(vm.Email))
                    return ResponseDTO.Error("Can not found Valid Email");

                if (string.IsNullOrEmpty(vm.UserName))
                {
                    vm.UserName = vm.Email.Substring(0, vm.Email.IndexOf("@"));
                }
                if (string.IsNullOrEmpty(vm.Password))
                {
                    vm.Password = GetPassword();
                }
                if (UserNameLenth < 3)
                {
                    vm.UserName = vm.Email;
                }

                var checkUser = _context.Users.Where(a => (a.Email != null && a.Email.ToLower() == vm.Email.ToLower()) || (a.UserName != null && a.UserName.ToLower() == vm.UserName.ToLower())).FirstOrDefault();
                if (checkUser != null)
                {
                    //await this.sendEmail(vm);
                    return ResponseDTO.ErrorData($"User Already Exist - {checkUser.Id} - {checkUser.FirstName}", vm);
                }
                if (vm.FirstName != "" && vm.UniqueId != "" && vm.UserName != "" && vm.Email != "")
                {
                    UserGender _gender = UserGender.Male;
                    if (vm.UserGender == null || vm.UserGender != 0)
                    {
                        _gender = UserGender.Female;
                    }
                    List<UserBranchsModel> _branchs = new List<UserBranchsModel>();
                    UserBranchsModel userBranchs;

                    var NewWorker = new AppUser
                    {
                        UserName = vm.UserName.Trim().ToLower(),
                        NormalizedUserName = vm.UserName.Trim().ToUpper(),
                        FirstName = vm.FirstName ?? "",
                        LastName = vm.LastName ?? vm.FirstName,
                        PhoneNumber = vm.PhoneNumber,
                        TenantId = 1,
                        UniqueId = vm.UniqueId,
                        Address = vm.Address ?? "",
                        AlternatePhoneNumber = vm.AlternateNumber,
                        BaseSalary = vm.BaseSalary,
                        CreatedBy = Convert.ToInt32(userId),
                        DateOfJoining = vm.DateOfJoin,
                        Designation = vm.Designation ?? "",
                        DepartmentCode = vm.DepartmentCode,
                        BusinessUnitCode = vm.BusinessUnitCode,
                        //Dob = vm.Dob,
                        Email = vm.Email.Trim().ToLower(),
                        NormalizedEmail = vm.Email.ToUpper(),
                        Gender = _gender,//  vm.Gender,
                        ParentId = vm.ParentId == 0 ? null : vm.ParentId,
                        JobName = vm.JobName,
                        TeamId = vm.TeamId,
                        //ScheduleId = vm.ScheduleId,

                        LeaveTypeId = vm.LeaveTypeId,
                        PrimarySalesTarget = vm.PrimarySalesTarget ?? 0,
                        SecondarySalesTarget = vm.SecondarySalesTarget ?? 0,
                        AvailableLeaveCount = vm.AvailableLeaveCount != null ? (int)vm.AvailableLeaveCount : 0,

                        UpdatedAt = DateTime.Now,
                        ImgUrl = vm.ImgUrl
                    };
                    vm.BranchCode = vm.BranchCode ?? vm.Address;
                    try
                    {
                        if (vm.BranchCode != null)
                        {
                            var checkBranch = await _context.Branches.FirstOrDefaultAsync(x => x.ERPCode != null && x.ERPCode.ToLower() == vm.BranchCode.ToLower());
                            if (checkBranch != null)
                            {
                                List<UserBranchsModel> userBranchsModels = new List<UserBranchsModel>();
                                var _newBranch = new UserBranchsModel
                                {
                                    BranchId = checkBranch.Id,
                                    IsPrimary = true,
                                    UpdatedAt = DateTime.UtcNow,
                                    CreatedBy = Convert.ToInt32(userId),
                                    UpdatedBy = Convert.ToInt32(userId),
                                    CreatedAt = DateTime.UtcNow
                                };
                                userBranchsModels.Add(_newBranch);
                                NewWorker.UserBranches = userBranchsModels;
                            }
                        }
                    }
                    catch
                    {

                    }

                    var passWord = vm.Password ?? "EmpApp@111";
                    var result = await _userManager.CreateAsync(NewWorker, passWord);
                    if (result.Succeeded)
                    {
                        await _userManager.AddToRoleAsync(NewWorker, UserRoles.Employee);
                        vm.Password = passWord;
                        await _ScdlSrvs.CreateDefualtSchedule(NewWorker);
                        //await _ScdlSrvs.CreateDefualtSchedule(NewWorker);
                        await this.sendEmail(vm);
                        AppLogHelper.CreateLogStatic("ERPUsers", $"User Name is :- {vm.UserName} Password Is {passWord}");
                        if (NewWorker.Id == null || NewWorker.Id == 0)
                            return ResponseDTO.Error("User did not Created!!");
                        return ResponseDTO.Succeeded("Done", NewWorker);
                    }
                    else
                    {
                        string errors = "";
                        foreach (var error in result.Errors)
                        {
                            errors += "Code:" + error.Code + "\n Description:" + error.Description + "\n";
                        }

                        return ResponseDTO.Error(errors);
                    }
                }
                else
                {
                    MsgResult += "FirstName,UniqueId,UserName,Email All is required";
                }
                return ResponseDTO.Error(MsgResult);
            }
            catch (Exception ex)
            {
                string _errorData = $"Exception - Unable to create employee {ex.Message} - {ex.InnerException?.Message}";
                _loger.LogError(ex.Message);
                return ResponseDTO.Error(_errorData);
            }
        }

        private string GetPassword(int length = 8)
        {
            const string valid = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
            StringBuilder res = new StringBuilder();
            Random rnd = new Random();
            while (0 < length--)
            {
                res.Append(valid[rnd.Next(valid.Length)]);
            }
            return res.ToString() ?? "EmpApp@111";
        }
        public async Task<ResponseDTO> UpdateUserRoles(UpdateUserRoles branch)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == branch.UserId);
                if (user != null)
                {
                    var UserRoles = _context.UserRoles.Where(r => r.UserId == user.Id).ToList();
                    var AllRoles = await _context.Roles
                        .Where(b => branch.UserRolesIds.Contains(b.Id))
                        .ToListAsync();


                    foreach (var item in branch.UserRolesIds)
                    {
                        bool _isOk = UserRoles.FirstOrDefault(b => b.RoleId == item) != null;
                        if (_isOk == false)
                        {
                            var newRecs = AllRoles.FirstOrDefault(b => b.Id == item);
                            if (newRecs != null)
                                await _userManager.AddToRoleAsync(user, newRecs.Name);
                        }
                    }
                    await _context.SaveChangesAsync();
                }
                return ResponseDTO.Succeeded(_data: branch);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }
        public async Task<ResponseDTO> SendEmail(CreateUpdateEmployee vm)
        {
            try
            {
                await this.sendEmail(vm);
                return ResponseDTO.Succeeded("Done", vm);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Unable to create employee {ex.Message} - {ex.InnerException?.Message}");
            }
        }
        private async Task sendEmail(CreateUpdateEmployee userData)
        {
            string _MSG = "";
            _MSG += $"Dear <b>{userData.FirstName}</b> <br />your account has been created.<br /> Please download Hala Meena Application from the below Link";
            _MSG += $"<br /><b>For Android</b> use this <a href=\"https://play.google.com/store/apps/details?id=com.technology.employeeapp\">Link</a>";
            _MSG += $"<br /><b>For IOS</b> use this <a href=\"https://apps.apple.com/us/app/meena-self-service/id6749280500/\">Link</a>";
            _MSG += $"<br /><br /><br />Your User Name is <b>{userData.UserName}</b>";
            _MSG += $"<br />Your password is <b>{userData.Password}</b>";

            await emailSender.SendEmailAsync(userData.Email, "New User Account In Hala Meena", _MSG, "", true);
        }

        public async Task<ResponseDTO> GetAllEmp(BaseFilterDto _serch = null)
        {
            var empData = _context.Users.Include(t => t.Team).Where(x => x.TenantId == _tenant.SetDefualtTenant()).AsQueryable();

            string _serchTxt = _serch?.SearchProperty ?? "";

            if (!string.IsNullOrEmpty(_serchTxt))
                empData = empData.Where(e =>
                   e.UniqueId != null && e.UniqueId.Contains(_serchTxt)
                || e.FirstName != null && e.FirstName.Contains(_serchTxt)
                || e.LastName != null && e.LastName.Contains(_serchTxt)
                );

            empData = ApplySorting(empData, _serch);

            int totalRecoreds = await empData.CountAsync();

            int pageSize = _serch?.PageSize ?? 100;
            int pageIndex = _serch?.PageIndex ?? 1;
            empData = empData.Skip((pageIndex - 1) * pageSize).Take(pageSize);

            var ResultData = await empData.Include(t => t.Team).Select(emp => new EmployeeVM
            {
                Id = emp.Id,
                FirstName = emp.FirstName,
                LastName = emp.LastName,
                WorkerCodeID = emp.UniqueId,
                Address = emp.Address,
                Email = emp.Email,
                Gender = emp.Gender,
                ParentId = emp.ParentId,
                PhoneNumber = emp.PhoneNumber,
                Status = emp.Status,
                UserName = emp.UserName,
                ImgUrl = emp.ImgUrl,
                TeamId = emp.TeamId,
                TeamName = emp.Team == null ? "" : emp.Team.Name
            }).ToListAsync();


            var _result = ResponseDTO.SuccessPaginatedRes(data: ResultData, totalRecoreds, _serch.PageIndex, _serch.PageSize);

            return _result;
        }

        public async Task<ResponseDTO> GetDropDownList(string? _search = "")
        {
            var empData = _context.Users.Where(x => x.Status == UserStatus.Active).AsQueryable();

            if (!string.IsNullOrEmpty(_search))
            {
                string _serchTxt = _search?.ToLower() ?? "";
                empData = empData.Where(e =>
                   e.UniqueId != null && e.UniqueId.Contains(_serchTxt)
                || e.FirstName != null && e.FirstName.Contains(_serchTxt)
                || e.LastName != null && e.LastName.Contains(_serchTxt)
                || e.UserName != null && e.UserName.Contains(_serchTxt)
                || e.Email != null && e.Email.Contains(_serchTxt)
                );
            }

            var ResultData = await empData.Select(emp => new
            {
                Id = emp.Id,
                Name = emp.UniqueId + " " + emp.FirstName,
            }).ToListAsync();


            var _result = ResponseDTO.Succeeded(_data: ResultData);

            return _result;
        }

        public async Task<ResponseDTO> GetEmployeeTeam(int UserId, BaseFilterDto _serch = null)
        {
            var empData = _context.Users.Include(t => t.Team).Where(x => x.ParentId != null && x.ParentId == UserId && x.Status == UserStatus.Active && x.TenantId == _tenant.SetDefualtTenant()).AsQueryable();

            string _serchTxt = _serch?.SearchProperty ?? "";

            if (!string.IsNullOrEmpty(_serchTxt))
                empData = empData.Where(e =>
                   e.UniqueId != null && e.UniqueId.Contains(_serchTxt)
                || e.FirstName != null && e.FirstName.Contains(_serchTxt)
                || e.LastName != null && e.LastName.Contains(_serchTxt)
                );

            empData = ApplySorting(empData, _serch);

            int totalRecoreds = await empData.CountAsync();

            int pageSize = _serch?.PageSize ?? 100;
            int pageIndex = _serch?.PageIndex ?? 1;
            empData = empData.Skip((pageIndex - 1) * pageSize).Take(pageSize);

            var ResultData = await empData.Include(t => t.Team).Select(emp => new EmployeeVM
            {
                Id = emp.Id,
                FirstName = emp.FirstName,
                LastName = emp.LastName,
                WorkerCodeID = emp.UniqueId,
                Address = emp.Address,
                Email = emp.Email,
                Gender = emp.Gender,
                ParentId = emp.ParentId,
                PhoneNumber = emp.PhoneNumber,
                Status = emp.Status,
                UserName = emp.UserName,
                ImgUrl = emp.ImgUrl,
                TeamId = emp.TeamId,
                TeamName = emp.Team == null ? "" : emp.Team.Name
            }).ToListAsync();


            var _result = ResponseDTO.SuccessPaginatedRes(data: ResultData, totalRecoreds, _serch.PageIndex, _serch.PageSize);

            return _result;
        }

        private IQueryable<AppUser> ApplySorting(IQueryable<AppUser> query, BaseFilterDto serch)
        {
            if (string.IsNullOrEmpty(serch?.SortProperty))
                return query.OrderByDescending(m => m.Id);
            else
            {
                var isAscending = serch.IsAscending ?? true;

                switch (serch.SortProperty.Trim().ToLower())
                {
                    case "date":
                        return isAscending == true ? query.OrderBy(m => m.DateOfJoining) : query.OrderByDescending(m => m.DateOfJoining);

                    case "employeeid":
                        return isAscending ? query.OrderBy(m => m.UniqueId) : query.OrderByDescending(m => m.UniqueId);

                    case "name":
                        return isAscending ? query.OrderBy(m => m.FirstName) : query.OrderByDescending(m => m.FirstName);

                    case "namear":
                        return isAscending ? query.OrderBy(m => m.LastName) : query.OrderByDescending(m => m.LastName);
                    case "id":
                        return isAscending ? query.OrderBy(m => m.Id) : query.OrderByDescending(m => m.Id);
                    default:
                        return query.OrderByDescending(m => m.Id);
                }
            }

        }

        public async Task<ResponseDTO> GetUserRoles(int UserID)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == UserID);
                if (user != null)
                {
                    var UserRoles = _context.UserRoles.Where(r => r.UserId == user.Id).ToList();
                    return ResponseDTO.Succeeded("Done", UserRoles);
                }
                return ResponseDTO.Error("Done");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Unable to create employee {ex.Message} - {ex.InnerException?.Message}");
            }

        }

        public async Task<ResponseDTO> SendDataByEmail()
        {
            int count = 0;
            var _usersData = await _context.Users.Include(t => t.Team).Where(x => x.Status == UserStatus.Active && x.TenantId == _tenant.SetDefualtTenant()).Select(emp => new CreateUpdateEmployee
            {
                UserName = emp.UserName,
                FirstName = emp.FirstName,
                LastName = emp.LastName,
                PhoneNumber = emp.PhoneNumber,
                UniqueId = emp.UniqueId,
                Address = emp.Address,
                AlternateNumber = emp.PhoneNumber,
                BaseSalary = emp.BaseSalary,
                Designation = emp.Designation,
                Email = emp.Email,
                ParentId = emp.ParentId,
                JobName = emp.JobName,
                TeamId = emp.TeamId,
                ScheduleId = emp.ScheduleId,
                LeaveTypeId = emp.LeaveTypeId,
                PrimarySalesTarget = emp.PrimarySalesTarget,
                SecondarySalesTarget = emp.SecondarySalesTarget,
                AvailableLeaveCount = emp.AvailableLeaveCount,
                ImgUrl = emp.ImgUrl,
                Password = emp.TempPassword,
                ConfirmPassword = emp.TempPassword,
                DateOfJoin = emp.DateOfJoining ?? DateTime.Now,
                Dob = emp.DateOfJoining,
                Id = emp.Id
            }).ToListAsync();

            foreach (var item in _usersData)
            {
                await sendEmail(item);
                count++;
            }

            return ResponseDTO.Succeeded($"Done {count}");
        }

        public async Task<ResponseDTO> UpdateUserFromERP(UpdateEmployeeData vm)
        {
            DateTime _todayDate = DateTime.Now;
            string NewEmail = vm.Email.ToLower();
            string newUserName = "";
            var user = await _context.Users.Include(u => u.UserBranches).ThenInclude(b => b.Branch).FirstOrDefaultAsync(x => x.Id == vm.UserId);

            bool isBannUser = vm.SuspendedDate <= _todayDate;

            if (user != null)
            {
                
                user.FirstName = vm.NameEN;
                user.LastName = vm.Name;
                user.PhoneNumber = vm.PhoneNumber;
                user.UniqueId = vm.UniqueId;
                user.PrimaryColor = "#E5E5E5";
                user.SecondaryColor = "#3E2D95";
                user.DateOfJoining = vm.DateOfJoin;
                user.SuspendedDate = vm.SuspendedDate ?? DateTime.MaxValue;
                user.ParentId = vm.ManagerId == 0 ? null : vm.ManagerId;
                user.DepartmentCode = vm.DepartmentCode;
                user.BusinessUnitCode = vm.BusinessUnitCode;
                user.Address = vm.BranchCode;
                user.Status = vm.SuspendedDate < _todayDate ? UserStatus.Banned : UserStatus.Active;
                user.DateOfBirth = vm.DateOfBirth ?? DateTime.Now;
                user.Gender = (vm.UserGender == null || vm.UserGender == 0) ? UserGender.Male : UserGender.Female;
                user.JobName = vm.JobName;
                user.UpdatedAt = _todayDate;
                if(!string.IsNullOrWhiteSpace(vm.Email)) //&& vm.Email.ToLower() != user?.Email?.ToLower())
                {
                    string[] parts = vm.Email.Split('@');
                     newUserName = parts[0];

                    user.Email = NewEmail.ToLower();
                    user.NormalizedEmail = NewEmail.ToUpper();

                    user.UserName = newUserName.ToLower();
                    user.NormalizedUserName = newUserName.ToUpper();
                }
                else
                {
                    if(isBannUser)
                    {
                        NewEmail = $"old_{user.Email}";
                        newUserName = $"old_{user.UserName}";

                        user.Email = NewEmail.ToLower();
                        user.NormalizedEmail = NewEmail.ToUpper();
                        user.UserName = newUserName.ToLower();
                        user.NormalizedUserName = newUserName.ToUpper();
                    }
                }

                try
                {
                    var currentPrimaryBranch = user.UserBranches.FirstOrDefault(x => x.IsPrimary == true);

                    if (currentPrimaryBranch == null || currentPrimaryBranch.Branch?.ERPCode?.ToLower() != vm.BranchCode?.ToLower())
                    {
                        // Remove old primary flags
                        foreach (var item in user.UserBranches)
                        {
                            item.IsPrimary = false;
                        }

                        var branch = await _context.Branches
                            .FirstOrDefaultAsync(x =>
                                x.ERPCode != null &&
                                x.ERPCode.ToLower() == vm.BranchCode.ToLower());

                        if (branch != null)
                        {
                            var existingRelation = user.UserBranches
                                .FirstOrDefault(x => x.BranchId == branch.Id);

                            if (existingRelation != null)
                            {
                                // Branch already linked → just make it primary
                                existingRelation.IsPrimary = true;
                                existingRelation.UpdatedAt = DateTime.UtcNow;
                            }
                            else
                            {
                                // Add new relation
                                var NewBranh = new UserBranchsModel
                                {
                                    UserId = user.Id,
                                    BranchId = branch.Id,
                                    IsPrimary = true,
                                    Tenant = Tenants.Internet,
                                    TenantId = user.TenantId == null ? (int)_tenant.SetDefualtTenant() : (int)user.TenantId,
                                    UpdatedAt = DateTime.UtcNow,
                                    CreatedAt = DateTime.UtcNow
                                };
                                _context.Add(NewBranh);
                            }
                        }
                    }
                }
                catch
                {
                }

                try
                {
                    _context.Update(user);
                    await _context.SaveChangesAsync();
                    var _result = ResponseDTO.Succeeded("Employee successfully updated", _data: user);
                    return _result;
                }
                catch (Exception ex)
                {
                    return ResponseDTO.Error($"Exception - {ex.Message} {ex.StackTrace}");
                }
            }
            return ResponseDTO.Error($"Error - Can not found User Id Or the account has been Suspended {vm.UserId}");
        }
    }
}
