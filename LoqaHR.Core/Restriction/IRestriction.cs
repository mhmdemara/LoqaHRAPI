namespace LoqaHR.Core.Restriction
{
    public interface IRestriction
    {
        Task<int> GetMaxAllowedEmployees(int tenantId);

        Task<int> GetMaxAllowedClients(int tenantId);

        Task<int> GetMaxAllowedAdmins(int tenantId);

        Task<int> GetMaxAllowedTeams(int tenantId);

        Task<int> GetMaxAllowedEmployePerTeams(int tenantId);


        Task<bool> CanCreateEmployee(int tenantId);

        Task<bool> CanCreateClient(int tenantId);

        Task<bool> CanCreateAdmin(int tenantId);

        Task<bool> CanCreateTeam(int tenantId);

        Task<bool> CanAddTeamMember(int tenantId, int teamId);
    }
}
