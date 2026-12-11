using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        /// <summary>Returns the room with its owner id in <see cref="ChatRoomModel.Owner"/>, or null if it does not exist.</summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        Task DeleteChatRoomAsync(int chatRoomId);

        Task EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);
    }
}
