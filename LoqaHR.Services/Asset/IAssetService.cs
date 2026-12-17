using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.AssetDtos;

namespace LoqaHR.Services.Asset
{
    public interface IAssetService
    {
        /// <summary>
        /// Assets, paged. With <c>filter.Email</c>: the assets of that employee (responsible employee code, or the user).
        /// A user who can't see every asset always gets his own assets only.
        /// </summary>
        Task<ResponseDTO> GetAll(AssetFilterDto filter, int currentUserId, bool canSeeAll);

        Task<ResponseDTO> GetById(string assetId, int currentUserId, bool canSeeAll);

        /// <summary>Upsert from the D365 asset push (does not touch the LoqaHR fields). A new asset goes straight into the asset workflow.</summary>
        Task<ResponseDTO> CreateFromERP(AssetDto recData, int currentUserId = 0);

        /// <summary>Requests an edit (workflow "AssetChangeRequests"); applied to the asset and sent to D365 on final approval.</summary>
        Task<ResponseDTO> RequestUpdate(AssetUpdateRequestDto request, int currentUserId);

        Task<ResponseDTO> CancelRequest(int requestId, int currentUserId, bool isAdmin);

        Task<ResponseDTO> ChangeRequests(string? assetId, RequestStatus? status);

        /// <summary>
        /// Asset change requests waiting for the approver with this e-mail (his own steps, his role steps and delegations).
        /// Empty e-mail = the current user. Without <paramref name="canQueryOthers"/> only the current user's own e-mail is allowed.
        /// </summary>
        Task<ResponseDTO> PendingByApproverEmail(string? approverEmail, int currentUserId, bool canQueryOthers, int pageIndex, int pageSize);

        /// <summary>Classifications = D365 asset major types (falls back to the ones already on the assets).</summary>
        Task<ResponseDTO> Classifications();

        /// <summary>Reads every asset from D365 and updates classification, priority, expected delivery date and responsible employee.</summary>
        Task<ResponseDTO> SyncFromErp(int currentUserId = 0);
    }
}
