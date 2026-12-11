using System.Threading.Tasks;

using ChatRoom.Services.Models.Message;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        Task<int> SaveMessageAsync(int chatRoomId, string ownerId, MessageFormModel model);
    }
}
