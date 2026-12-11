using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            // Act
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);

            // Assert
            Assert.That(model.ChatRooms, Has.Count.EqualTo(2));

            var london = model.ChatRooms.Single(c => c.Id == this.testDb.LondonChatRoom.Id);
            Assert.That(london.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(london.Owner, Is.EqualTo(this.testDb.GuestUser.UserName));

            var uni = model.ChatRooms.Single(c => c.Id == this.testDb.UniChatRoom.Id);
            Assert.That(uni.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(uni.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsEmptyListForUserWithoutRooms()
        {
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(model.ChatRooms, Is.Empty);
        }
    }
}
