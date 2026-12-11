using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<int> SaveMessageAsync(int chatRoomId, string ownerId, MessageFormModel model)
        {
            Message message = new Message
            {
                Content = model.NewMessage,
                ChatRoomId = chatRoomId,
                OwnerId = ownerId,
            };

            await this.dbContext.Messages.AddAsync(message);
            await this.dbContext.SaveChangesAsync();

            return message.Id;
        }
    }
}
