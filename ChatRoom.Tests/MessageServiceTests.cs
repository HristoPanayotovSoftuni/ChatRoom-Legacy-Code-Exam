using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;
            int messagesBefore = await this.dbContext.Messages.CountAsync();
            var model = new MessageFormModel { NewMessage = "Hello, group!" };

            // Act
            int messageId = await this.messageService
                .SaveMessageAsync(roomId, this.testDb.GuestUser.Id, model);

            // Assert
            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));

            Message saved = await verifyContext.Messages.SingleAsync(m => m.Id == messageId);
            Assert.That(saved.Content, Is.EqualTo("Hello, group!"));
            Assert.That(saved.ChatRoomId, Is.EqualTo(roomId));
            Assert.That(saved.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
        }
    }
}
