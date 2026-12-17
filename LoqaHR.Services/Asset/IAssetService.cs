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

        /// <summary>
        /// Upsert from the D365 asset push (does not touch the LoqaHR fields, nor values edited here and not sent yet).
        /// A new asset, and an asset whose branch changed, are sent for approval (workflow "Assets").
        /// </summary>
        Task<ResponseDTO> CreateFromERP(AssetDto recData, int currentUserId = 0);

        /// <summary>
        /// Saves a correction of the asset's values directly (no approval), flags the asset (NeedsErpUpdate) and queues
        /// it for D365. A change of the branch starts the approval workflow "Assets" again.
        /// </summary>
        Task<ResponseDTO> UpdateAsset(AssetUpdateRequestDto request, int currentUserId);

        /// <summary>Branches an asset can be in (D365 codes of the branches screen + codes used on assets).</summary>
        Task<ResponseDTO> BranchList();

        /// <summary>
        /// Assets (new / branch changed) waiting for the approver with this e-mail (his own steps, his role steps and delegations).
        /// Empty e-mail = the current user. Without <paramref name="canQueryOthers"/> only the current user's own e-mail is allowed.
        /// </summary>
        Task<ResponseDTO> PendingByApproverEmail(string? approverEmail, int currentUserId, bool canQueryOthers, int pageIndex, int pageSize);

        /// <summary>Classifications = D365 asset major types (falls back to the ones already on the assets).</summary>
        Task<ResponseDTO> Classifications();

        /// <summary>
        /// Reads every asset from D365 and updates classification, priority, expected delivery date and responsible employee
        /// (not for assets edited here and not sent yet). New assets are sent for approval (not on the very first import).
        /// </summary>
        Task<ResponseDTO> SyncFromErp(int currentUserId = 0);
    }
}
