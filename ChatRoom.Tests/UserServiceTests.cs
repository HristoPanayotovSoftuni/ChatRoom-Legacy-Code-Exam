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
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            // Assert: only Maria is not a member of the London room
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            // Act
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var members = await verifyContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == this.testDb.LondonChatRoom.Id)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();
            Assert.That(members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.Id,
                this.testDb.GuestUserTwo.Id,
                this.testDb.UserMaria.Id,
            }));

            // Maria is no longer offered as a candidate to add.
            UserFormModel candidates = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);
            Assert.That(candidates.Users, Is.Empty);
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateIsRejected()
        {
            // Act: GuestUserTwo is already a member of London
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.CountMembershipsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id), Is.EqualTo(1));
            Assert.That(await this.CountRoomMembersAsync(this.testDb.LondonChatRoom.Id), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwnerIsRejected()
        {
            // Act: GuestUserTwo is a member, but not the owner, of London
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.CountMembershipsAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id), Is.Zero);
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoomOrUserIsRejected()
        {
            MembershipResult missingRoom = await this.userService.AddUserToRoomAsync(
                999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);
            MembershipResult emptyUser = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, null, this.testDb.GuestUser.Id);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(emptyUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.CountRoomMembersAsync(this.testDb.LondonChatRoom.Id), Is.EqualTo(2));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            // Assert: the owner (GuestUser) is not offered, only the other member
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(await this.userService.GetUsersToRemoveAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            // Act
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.CountMembershipsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id), Is.Zero);
            Assert.That(await this.CountMembershipsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id), Is.EqualTo(1));

            // GuestUserTwo's membership in the other room is untouched.
            Assert.That(await this.CountMembershipsAsync(this.testDb.UniChatRoom.Id, this.testDb.GuestUserTwo.Id), Is.EqualTo(1));

            // The removed user is now offered as a candidate to add again.
            UserFormModel candidates = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);
            Assert.That(candidates.Users.Select(u => u.Id), Does.Contain(this.testDb.GuestUserTwo.Id));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwnerIsRejected()
        {
            // Act: GuestUser is a member, but not the owner, of the Uni room
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.UniChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.CountRoomMembersAsync(this.testDb.UniChatRoom.Id), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidRequestsAreRejected()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;

            MembershipResult missingRoom = await this.userService.RemoveUserFromRoomAsync(999, this.testDb.GuestUserTwo.Id, ownerId);
            MembershipResult missingUser = await this.userService.RemoveUserFromRoomAsync(roomId, "no-such-user", ownerId);
            MembershipResult notMember = await this.userService.RemoveUserFromRoomAsync(roomId, this.testDb.UserMaria.Id, ownerId);
            MembershipResult owner = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(notMember, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(owner, Is.EqualTo(MembershipResult.CannotRemoveOwner));
            Assert.That(await this.CountRoomMembersAsync(roomId), Is.EqualTo(2));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(4));
        }

        private async Task<int> CountMembershipsAsync(int chatRoomId, string userId)
        {
            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            return await verifyContext.ChatRoomsUsers
                .CountAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
        }

        private async Task<int> CountRoomMembersAsync(int chatRoomId)
        {
            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            return await verifyContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == chatRoomId);
        }
    }
}
