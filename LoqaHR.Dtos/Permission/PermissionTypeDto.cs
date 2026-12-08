namespace LoqaHR.Dtos.Permission
{
    public class PermissionTypeDto : UpdatePermissionType
    {
        public int Id { get; set; }
    }
    public class UpdatePermissionType : CreatePermissionType
    {
        public int Id { get; set; }
    }
    public class CreatePermissionType
    {
        public string Name { get; set; }

        public int MaxPerMonth { get; set; } = 0;
        public int MaxPerYear { get; set; } = 0;

        public TimeSpan MaxPerRequest { get; set; } = TimeSpan.Zero;
    }
}
