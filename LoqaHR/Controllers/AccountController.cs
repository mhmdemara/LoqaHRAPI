using LoqaHR.Access;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Services.Extensions;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Tenant;
using LoqaHRAPI.Controllers;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using static LoqaHRAPI.Routes.APIRoutes;
using LoqaHR.Dtos.ViewModels.Account;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]

    public class AccountController : BaseController
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;
        private readonly IWebHostEnvironment _hostingEnvironment;
        private readonly ITenant _tenant;
        private readonly AppDbContext _context;

        public AccountController(UserManager<AppUser> userManager,
            RoleManager<AppRole> roleManager,
            IWebHostEnvironment hostingEnvironment,
            ITenant tenant,
            AppDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _hostingEnvironment = hostingEnvironment;
            _tenant = tenant;
            _context = context;
        }


        [HttpGet(APIRoutes.Account.GetAllUsers)]
        public async Task<IActionResult> Users()
        {
            var users = await _context.Users.Select(x => new EdtUserVM
            {
                Id = x.Id,
                FirstName = x.FirstName,
                LastName = x.LastName,
                Designation = x.Designation,
                Email = x.Email,
                Gender = x.Gender,
                PhoneNumber = x.PhoneNumber,
                UserName = x.UserName,
                ImgUrl = x.ImgUrl
            }).ToListAsync();

            return Ok(users);
        }

        [HttpGet(APIRoutes.Account.GetUserById)]
        public async Task<IActionResult> GetUserById(int id)
        {
            var user = await _context.Users.Select(x => new EdtUserVM
            {
                Id = x.Id,
                FirstName = x.FirstName,
                LastName = x.LastName,
                Designation = x.Designation,
                Email = x.Email,
                Gender = x.Gender,
                PhoneNumber = x.PhoneNumber,
                UserName = x.UserName,
                ImgUrl = x.ImgUrl
            }).FirstOrDefaultAsync(x => x.Id == id);

            return Ok(user);
        }

        [HttpPost(APIRoutes.Account.CreateUser)]
        public async Task<IActionResult> Create([FromForm] CreateUserVM vm)
        {
            if (ModelState.IsValid)
            {
                vm.UserName = vm.UserName.Trim();
                vm.PhoneNumber = vm.PhoneNumber.Trim();
                vm.Email = vm.Email.Trim();

                if (await _context.Users.AnyAsync(x => x.UserName.ToLower() == vm.UserName.ToLower()))
                {
                    ModelState.AddModelError("UserName", "Username already exists");
                    return Ok(vm);
                }

                if (await _context.Users.AnyAsync(x => x.PhoneNumber.ToLower() == vm.PhoneNumber.ToLower()))
                {
                    ModelState.AddModelError("PhoneNumber", "Phone number already exists");
                    return Ok(vm);
                }

                if (await _context.Users.AnyAsync(x => x.Email.ToLower() == vm.Email.ToLower()))
                {
                    ModelState.AddModelError("Email", "Email already exists");
                    return Ok(vm);
                }

                // Load branches from DB
                var selectedBranches = await _context.Branches.Where(b => vm.UserBranchIds.Contains(b.Id)).ToListAsync();

                AppUser user = new AppUser
                {
                    FirstName = vm.FirstName,
                    LastName = vm.LastName,
                    UserName = vm.UserName,
                    NormalizedUserName = vm.UserName.ToUpper(),
                    Email = vm.Email,
                    PhoneNumber = vm.PhoneNumber,
                    Gender = vm.Gender,
                     //DateOfBirth = vm.date
                    TenantId = _tenant.SetDefualtTenant(),
                    Designation = vm.Designation,
                    ImgUrl = vm.File != null ? await SaveProfilePicture(vm.UserName, vm.File) : null,
                    //Branches = selectedBranches
                };

                foreach (var item in selectedBranches)
                {
                    user.UserBranches.Add(new UserBranchsModel
                    {
                        UserId = user.Id,
                        BranchId = item.Id,//branch.Id,
                        IsPrimary = false,
                        CreatedAt = DateTime.Now
                    });
                }

                try
                {
                    var result = await _userManager.CreateAsync(user, vm.ConfirmPassword);

                    if (result.Succeeded)
                    {
                        var roles = await _context.Roles.Where(x => vm.RoleIds.Contains(x.Id)).ToListAsync();

                        if (roles != null)
                        {
                            await _userManager.AddToRolesAsync(user, roles.Select(xx => xx.Name));
                        }

                        return Ok(vm);
                    }
                    else
                    {
                        return BadRequest("Error while saving user: " + string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
                catch (Exception ex)
                {
                    return BadRequest("Exception while saving user: " + ex.Message);
                }
            }

            return Ok(vm); // Return back to form if model is invalid
        }

        [HttpPost(APIRoutes.Account.UpdateUser)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUser([FromForm] EdtUserVM vm)
        {
            if (ModelState.IsValid)
            {
                if (await _context.Users.AnyAsync(x => x.UserName.ToLower() == vm.UserName.ToLower() && x.Id != vm.Id))
                {
                    return BadRequest("User name already exists");
                }

                if (await _context.Users.AnyAsync(x => x.PhoneNumber.ToLower() == vm.PhoneNumber.ToLower() && x.Id != vm.Id))
                {
                    return BadRequest("Phone number already exists");
                }

                var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == vm.Id);
                user.UserName = vm.UserName.ToLower();
                user.NormalizedUserName = vm.UserName.ToUpper();
                user.FirstName = vm.FirstName;
                user.LastName = vm.LastName;
                user.PhoneNumber = vm.PhoneNumber;
                //user.DateOfBirth = vm.DateOfBirth ?? DateTime.Now;
                user.Designation = vm.Designation;
                user.Email = vm.Email.ToLower();
                user.NormalizedEmail = vm.Email.ToUpper();
                user.Gender = vm.Gender;

                if (vm.File != null)
                {
                    user.ImgUrl = await SaveProfilePicture(vm.UserName, vm.File);
                }
                try
                {
                    _context.Update(user);
                    await _context.SaveChangesAsync();
                }
                catch (Exception)
                {
                    return BadRequest("Unable to update employee");
                }
            }

            return Ok("Employee successfully updated");
        }
        [HttpDelete(APIRoutes.Account.DeleteUser)]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId);


            if (user == null) return NotFound();

            if (user.UserName == "adminuser")
            {
                return BadRequest("Unable to delete super admin");
            }
            else
            {
                _context.Remove(user);
                await _context.SaveChangesAsync();

                return Ok("User deleted");
            }

        }

        [HttpGet(APIRoutes.Account.GetAllRoles)]
        public async Task<IActionResult> Roles()
        {
            var roles = await _context.Roles.Select(x => new RoleVM
            {
                Id = x.Id,
                Name = x.Name,
            }).ToListAsync();

            var _result = ResponseDTO.Succeeded("Done", roles);

            return Ok(_result);
        }

        [HttpGet(APIRoutes.Account.GetRoleById)]
        public async Task<IActionResult> GetRoleById(int id)
        {
            var role = await _context.Roles.Select(x => new RoleVM
            {
                Id = x.Id,
                Name = x.Name,
            }).FirstOrDefaultAsync(x => x.Id == id);

            return Ok(role);
        }

        [HttpGet(APIRoutes.Account.Profile)]
        public async Task<IActionResult> Profile()
        {

            if (User?.Identity?.IsAuthenticated != true)
            {
                return Ok(ResponseDTO.Error("User is not authenticated"));
            }
            var userId = HttpContext.GetUserId();

            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (user != null)
            {

                ProfileVM vm = new ProfileVM()
                {
                    Id = user.Id,
                    DateOfJoining = user.DateOfJoining ?? DateTime.Now,
                    Designation = user.Designation ?? "",
                    Dob = user.DateOfBirth ?? DateTime.Now,
                    DateOfBirth = user.DateOfBirth ?? DateTime.Now,
                    FirstName = user.FirstName,
                    Gender = user.Gender,
                    ImgUrl = user.ImgUrl,
                    LastName = user.LastName,
                    Status = user.Status,
                    UserName = user.UserName ?? "",
                    BranchName = user.Address ?? "",
                    Department = user.DepartmentCode ?? "",
                    PhoneNumber = user.PhoneNumber ?? "",
                    EmployeeId = user.UniqueId ?? ""
                };
                return Ok(ResponseDTO.Succeeded(_data: vm));
            }

            return Ok(ResponseDTO.Error("User is not authenticated"));

        }

        [HttpGet(APIRoutes.Account.UsersList)]
        public async Task<IActionResult> UsersList()
        {
            return Ok(await GetUsersAsync());
        }

        [HttpGet(APIRoutes.Account.ResetPasswordByAdmin)]
        public IActionResult ResetPasswordByAdmin(int? userId)
        {

            if (userId == null) return NotFound();

            ResetPasswordVM resetPasswordVM = new ResetPasswordVM();
            resetPasswordVM.UserId = userId.Value;
            return Ok(resetPasswordVM);

        }

        [HttpPost((APIRoutes.Account.ResetPasswordByAdmin))]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> ResetPasswordByAdmin([FromBody] ResetPasswordVM vm)
        {
            var user = await _context.Users.FindAsync(vm.UserId);

            if (user == null)
            {
                return BadRequest("Invalid user");
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            if (string.IsNullOrEmpty(token))
            {
                return BadRequest("Unable to generate token");
            }

            var result = await _userManager.ResetPasswordAsync(user, token, vm.ConfirmPassword);

            if (result.Succeeded)
            {
                return Ok();
            }

            return BadRequest("Unable to change password");
        }


        [HttpPost((APIRoutes.Account.ChangePassword))]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM vm)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);

                if (!await _userManager.CheckPasswordAsync(user, vm.OldPassword))
                {
                    return Ok(vm);
                }

                var result = await _userManager.ChangePasswordAsync(user, vm.OldPassword, vm.ConfirmPassword);

                if (!result.Succeeded)
                {
                    return Ok(vm);
                }
            }

            return Ok(vm);
        }

        [HttpGet((APIRoutes.Account.Details))]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context == null)
            {
                return NotFound();
            }

            var vm = await GetUserDetailsById(id.Value);

            if (vm == null)
            {
                return NotFound();
            }

            return Ok(vm);
        }
        private async Task<UserViewModel> GetUserDetailsById(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            var role = await _userManager.GetRolesAsync(user);

            UserViewModel vm = new UserViewModel
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Designation = user.Address,
                Gender = user.Gender,
                ChildCount = user.ParentId,
                PhoneNumber = user.PhoneNumber,
                Role = role.FirstOrDefault(),
                UserName = user.UserName,
                Email = user.Email,
                Status = user.Status
            };

            return vm;
        }
        private async Task<List<UserViewModel>> GetUsersAsync()
        {
            IList<AppUser> users = await _context.Users
                    .Where(x => x.TenantId == _tenant.SetDefualtTenant())
                    .Where(x => x.ScheduleId == null && x.TeamId == null)
                    .ToListAsync();


            List<UserViewModel> vms = new List<UserViewModel>();

            foreach (var user in users)
            {
                var role = _userManager.GetRolesAsync(user).Result.First();

                vms.Add(new UserViewModel
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Designation = user.Designation,
                    Gender = user.Gender,
                    ChildCount = users.Count(x => x.ParentId == user.Id),
                    PhoneNumber = user.PhoneNumber,
                    Role = role,
                    Status = user.Status,
                    Email = user.Email,
                });
            }

            return vms;
        }
        private async Task<List<SelectListItem>> GetRolesSelectList()
        {
            return await _context.Roles
                .Where(x => x.Name.ToLower() != UserRoles.Employee && x.Name.ToLower() != UserRoles.SuperAdmin)
                .Select(x => new SelectListItem
                {
                    Text = x.Name,
                    Value = x.Id.ToString()
                }).ToListAsync();
        }
        private async Task<List<SelectListItem>> GetRolesSelectList(int id)
        {
            return await _context.Roles
                .Where(x => x.Name.ToLower() != UserRoles.Employee && x.Name.ToLower() != UserRoles.SuperAdmin)
                .Select(x => new SelectListItem
                {
                    Text = x.Name,
                    Value = x.Id.ToString(),
                    Selected = x.Id == id
                }).ToListAsync();
        }
        private async Task<string> SaveProfilePicture(string userName, IFormFile file)
        {
            string folderName = "Upload/Profile/";
            string webRootPath = _hostingEnvironment.WebRootPath;
            string newPath = Path.Combine(webRootPath, folderName);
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
    }
}
