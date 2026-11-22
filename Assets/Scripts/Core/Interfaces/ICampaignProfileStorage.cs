using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    /// <summary>
    /// Persistence contract for campaign progression (unlocked level index 1..7) and player commander name.
    /// Kept segregated from battle save/load per Interface Segregation Principle (ISP).
    /// </summary>
    public interface ICampaignProfileStorage
    {
        void SaveCampaignProfile(CampaignProfile profile);
        CampaignProfile LoadCampaignProfile();
    }
}
