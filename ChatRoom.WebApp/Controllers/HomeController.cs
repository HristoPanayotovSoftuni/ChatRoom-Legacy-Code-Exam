using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHomeService homeService;

        public HomeController(IHomeService homeService)
        {
            this.homeService = homeService;
        }

        public async Task<IActionResult> Index()
        {
            if (!this.User.Identity.IsAuthenticated)
            {
                return this.View();
            }

            HomeViewModel homeModel = await this.homeService.GetUserRoomsAsync(this.User.Id());

            return this.View(homeModel);
        }

        public IActionResult Error401() 
            => View();

        public IActionResult Error404()
            => View();
    }
}
