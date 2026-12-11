using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = roomId, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = roomId, OwnerId = this.testDb.GuestUserTwo.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(roomId, this.testDb.GuestUserTwo.Id);

            // Assert
            Assert.That(details, Is.Not.Null);
            Assert.That(details.Id, Is.EqualTo(roomId));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(details.Members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
            Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(details.Messages.Select(m => m.Owner), Is.EqualTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsRoomWithOwnerId()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(await this.chatService.GetChatRoomAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_ExistsAndIsMember_ReturnCorrectValues()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.ExistsAsync(roomId), Is.True);
            Assert.That(await this.chatService.ExistsAsync(999), Is.False);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            var model = new ChatRoomFormModel { Name = "Maria's Room" };

            // Act
            int newRoomId = await this.chatService.SaveChatRoomAsync(model, this.testDb.UserMaria.Id);

            // Assert
            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));

            Data.ChatRoom saved = await verifyContext.ChatRooms
                .Include(c => c.Members)
                .SingleAsync(c => c.Id == newRoomId);
            Assert.That(saved.Name, Is.EqualTo("Maria's Room"));
            Assert.That(saved.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));
            Assert.That(saved.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "To be deleted",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRooms.AnyAsync(c => c.Id == roomId), Is.False);
            Assert.That(await verifyContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId), Is.False);
            Assert.That(await verifyContext.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);

            // The other room is untouched.
            int otherRoomId = this.testDb.UniChatRoom.Id;
            Assert.That(await verifyContext.ChatRooms.AnyAsync(c => c.Id == otherRoomId), Is.True);
            Assert.That(await verifyContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == otherRoomId), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;
            var model = new ChatRoomFormModel { Name = "Renamed Group" };

            // Act
            await this.chatService.EditChatRoomAsync(roomId, model);

            // Assert
            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Data.ChatRoom room = await verifyContext.ChatRooms.SingleAsync(c => c.Id == roomId);
            Assert.That(room.Name, Is.EqualTo("Renamed Group"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
        }
    }
}
