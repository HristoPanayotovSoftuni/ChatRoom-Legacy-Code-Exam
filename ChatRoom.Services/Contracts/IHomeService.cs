using System.Threading.Tasks;

using ChatRoom.Services.Models.Home;

namespace ChatRoom.Services.Contracts
{
    public interface IHomeService
    {
        Task<HomeViewModel> GetUserRoomsAsync(string userId);
    }
}
