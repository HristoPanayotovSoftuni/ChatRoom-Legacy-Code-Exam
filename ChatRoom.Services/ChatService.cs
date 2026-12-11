using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<bool> ExistsAsync(int chatRoomId)
            => await this.dbContext.ChatRooms.AnyAsync(c => c.Id == chatRoomId);

        public async Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

        public async Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
            => await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Owner = c.OwnerId,
                })
                .FirstOrDefaultAsync();

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
        {
            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == currentUserId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync();

            var room = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new
                {
                    c.Id,
                    c.OwnerId,
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = c.Members
                        .Select(m => m.ChatUser.UserName)
                        .OrderBy(name => name)
                        .ToList(),
                })
                .FirstOrDefaultAsync();

            if (room == null)
            {
                return null;
            }

            return new ChatRoomViewModel
            {
                Id = room.Id,
                CurrentUser = currentUserName,
                OwnerId = room.OwnerId,
                Messages = room.Messages,
                Members = room.Members,
            };
        }

        public async Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = model.Name,
                OwnerId = ownerId,
            };

            // The owner is always a member of the room they create.
            room.Members.Add(new ChatRoomUser
            {
                ChatUserId = ownerId,
            });

            await this.dbContext.ChatRooms.AddAsync(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task DeleteChatRoomAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(c => c.Members)
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == chatRoomId);

            if (room == null)
            {
                return;
            }

            this.dbContext.ChatRoomsUsers.RemoveRange(room.Members);
            this.dbContext.Messages.RemoveRange(room.Messages);
            this.dbContext.ChatRooms.Remove(room);

            await this.dbContext.SaveChangesAsync();
        }

        public async Task EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);

            if (room == null)
            {
                return;
            }

            room.Name = model.Name;
            await this.dbContext.SaveChangesAsync();
        }
    }
}
