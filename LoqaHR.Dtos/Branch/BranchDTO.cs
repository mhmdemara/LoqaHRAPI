namespace LoqaHR.Dtos.Branch
{
    public class BranchDTO
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class CreateBranch
    {
        public string Name { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public double? AllowedMeters { get; set; } = 250;
    }

    public class UpdateBranch : CreateBranch
    {
        public int Id { get; set; }
    }
    public class UpdateUserBranch
    {
        public int UserId { get; set; }

        public List<int> UserBranchIds { get; set; }

    }

    public class UpdateBranchUsers
    {
        public int BranchId { get; set; }

        public List<int> UsersIds { get; set; }

    }

    public class BranchesDto
    {
        public int Id { get; set; }

        public string Name { get; set; }
    }
    public class BranchUsersDto : BranchesDto
    {
        public List<UsersDto> users { get; set; }

    }

    public class UsersDto
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public string WorkerCodeID { get; set; }
    }
    public class UserBranchesDto : UsersDto
    {
        public List<BranchesDto> Branches { get; set; }
    }

}
