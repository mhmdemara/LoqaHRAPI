using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Branch;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Data;


namespace LoqaHR.Services.Branch
{
    public class BranchService : IBranchService
    {
        private readonly AppDbContext _context;
        protected readonly IHttpContextAccessor httpContext;
        public BranchService(AppDbContext context, IHttpContextAccessor _httpContext)
        {
            _context = context;
            httpContext = _httpContext;
        }
        public async Task<ResponseDTO> GetBranchesAsync()
        {
            var _result = await _context.Branches.ToListAsync();

            return ResponseDTO.Succeeded(_data: _result);
        }
        public async Task<ResponseDTO> GetBranchesDDl()
        {
            var _result = await _context.Branches.Select(bran => new BranchDTO { Id = bran.Id, Name = bran.Name }).ToListAsync();
            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> GetBranchUsers(int BranchId)
        {
            var _result = await _context.Branches.Where(b => b.Id == BranchId).Include(i => i.UserBranches).ThenInclude(i => i.User).Select(bran => new BranchUsersDto

            {
                Id = bran.Id,
                Name = bran.Name,
                users = bran.UserBranches.Select(usr => new UsersDto
                {
                    Id = usr.UserId,
                    Name = usr.User.EmplyeeName,
                    WorkerCodeID = usr.User.UniqueId
                }).ToList()
            }).FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> GetUserBranches(int UserId)
        {
            var _result = await _context.Users.Where(b => b.Id == UserId).Include(i => i.UserBranches).ThenInclude(i => i.Branch).Select(usr => new UserBranchesDto
            {
                Id = usr.Id,
                Name = usr.EmplyeeName,
                WorkerCodeID = usr.UniqueId,
                Branches = usr.UserBranches.Select(bran => new BranchesDto
                {
                    Id = bran.BranchId,
                    Name = bran.Branch.Name
                }).ToList()
            }).FirstOrDefaultAsync();

            return ResponseDTO.Succeeded(_data: _result);
        }
        public async Task<ResponseDTO> GetBranchByIdAsync(int id)
        {
            var _result = await _context.Branches.FindAsync(id);

            return ResponseDTO.Succeeded(_data: _result);
        }
        public async Task<ResponseDTO> CreateBranchAsync(CreateBranch RecModel)
        {
            var userid = httpContext.HttpContext.GetUserId();
            BranchModel branch = new BranchModel();
            branch.Name = RecModel.Name;
            int substringLen = 10;
            if (RecModel.Name.Length > 0)
                substringLen = RecModel.Name.Length;
            branch.ShortName = RecModel.Name.Substring(0, substringLen);
            branch.Latitude = RecModel.Latitude;
            branch.Longitude = RecModel.Longitude;
            branch.AllowedMeters = branch.AllowedMeters;
            branch.CreatedAt = DateTime.UtcNow;
            branch.UpdatedAt = DateTime.UtcNow;

            branch.AllowedMeters = 50;
            branch.CreatedBy = userid;//
            branch.UpdatedBy = userid;//
            _context.Branches.Add(branch);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: branch);
        }
        public async Task<ResponseDTO> UpdateBranchAsync(int id, UpdateBranch branch)
        {
            var userid = httpContext.HttpContext.GetUserId();
            var existingBranch = await _context.Branches.FindAsync(id);
            if (existingBranch == null)
                return ResponseDTO.Error("Can not find the record");

            // Update fields
            existingBranch.Name = branch.Name;
            existingBranch.Latitude = branch.Latitude;
            existingBranch.Longitude = branch.Longitude;
            existingBranch.AllowedMeters = branch.AllowedMeters;
            existingBranch.UpdatedAt = DateTime.UtcNow;
            existingBranch.UpdatedBy = userid;// branch.UpdatedBy;

            await _context.SaveChangesAsync();


            return ResponseDTO.Succeeded(_data: existingBranch);
        }
        public async Task<ResponseDTO> DeleteBranchAsync(int id)
        {
            var branch = await _context.Branches.FindAsync(id);
            if (branch == null)
                return ResponseDTO.Error("Can not find the record");

            _context.Branches.Remove(branch);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: branch);
        }

        public async Task<ResponseDTO> UpdateUserBranch(UpdateUserBranch modelData)
        {
            try
            {
                var user = await _context.Users.Include(u => u.UserBranches).ThenInclude(i => i.Branch)
                              .FirstOrDefaultAsync(u => u.Id == modelData.UserId);

                if (user != null)
                {

                    var branchesList = await _context.Branches
                        .Where(b => modelData.UserBranchIds.Contains(b.Id))
                        .ToListAsync();


                    foreach (var item in modelData.UserBranchIds)
                    {
                        bool _isOk = user.UserBranches.FirstOrDefault(b => b.BranchId == item) != null;
                        if (_isOk == false)
                        {
                            var newRecs = branchesList.FirstOrDefault(b => b.Id == item);

                            if (newRecs != null)
                            {
                                var _newRecos = new UserBranchsModel
                                {
                                    UserId = modelData.UserId,
                                    BranchId = item,
                                    TenantId = newRecs.TenantId,
                                    IsPrimary = false,
                                    CreatedAt = DateTime.Now, // example extra field
                                    UpdatedAt = DateTime.Now,
                                };
                                _context.Add(_newRecos);
                            }
                        }
                    }
                    await _context.SaveChangesAsync();
                }
                return ResponseDTO.Succeeded(_data: modelData);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> UpdateBranchUsers(UpdateBranchUsers modelData)
        {
            try
            {
                var checkBranch = await _context.Branches.Include(u => u.UserBranches).ThenInclude(u => u.User)
                              .FirstOrDefaultAsync(u => u.Id == modelData.BranchId);

                if (checkBranch != null)
                {

                    var usersList = await _context.Users
                        .Where(b => modelData.UsersIds.Contains(b.Id))
                        .ToListAsync();


                    foreach (var item in modelData.UsersIds)
                    {
                        bool _isOk = checkBranch.UserBranches.FirstOrDefault(b => b.UserId == item) != null;
                        if (_isOk == false)
                        {
                            var newRecs = usersList.FirstOrDefault(b => b.Id == item);
                            if (newRecs != null)
                            {
                                var _newRecos = new UserBranchsModel
                                {
                                    UserId = item,
                                    BranchId = modelData.BranchId,
                                    IsPrimary = false,
                                    CreatedAt = DateTime.Now // example extra field
                                };
                                checkBranch.UserBranches.Add(_newRecos);
                            }

                        }
                    }
                    await _context.SaveChangesAsync();
                }
                return ResponseDTO.Succeeded(_data: modelData);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }
    }
}
