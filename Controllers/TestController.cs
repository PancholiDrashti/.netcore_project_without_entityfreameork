using Microsoft.AspNetCore.Mvc;
using InterviewEcommerce.Data;

namespace InterviewEcommerce.Controllers
{
    public class TestController : Controller
    {
        private readonly DBConnection _db;

        public TestController(DBConnection db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                using var connection = _db.GetConnection();

                await connection.OpenAsync();

                return Content(
                    "MySQL Database Connected Successfully!");
            }
            catch (Exception ex)
            {
                return Content(ex.Message);
            }
        }
    }
}
