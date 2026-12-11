using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        /// <summary>Users who are not members of the room, or null if the room does not exist.</summary>
        Task<UserFormModel> GetUsersToAddAsync(int chatRoomId);

        /// <summary>Members of the room except its owner, or null if the room does not exist.</summary>
        Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId);

        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
