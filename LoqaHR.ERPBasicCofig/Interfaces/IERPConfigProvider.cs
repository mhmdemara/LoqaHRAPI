using LoqaHR.ERPBasicCofig.Model;

namespace LoqaHR.ERPBasicCofig.Interfaces
{
    /// <summary>
    /// The ERP connection of the current company (base URL, Azure AD application, data area). Kept by each
    /// company in its settings; implemented by the API so this project needs no database.
    /// </summary>
    public interface IERPConfigProvider
    {
        APIAuthenticateContract Get();
    }
}
