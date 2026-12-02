using Microsoft.AspNetCore.Mvc;
using pr37.Models;
using pr37.Storage;

namespace pr37.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EquipmentController : ControllerBase
    {
        // GET /api/equipment
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(eqiStor.Load());
        }

        // GET /api/equipment/{id}
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);
            if (item == null)
                return NotFound("Устройство не найдено");

            return Ok(item);
        }

        // GET /api/equipment/available
        [HttpGet("available")]
        public IActionResult GetAvailable()
        {
            var items = eqiStor.Load();
            return Ok(items.Where(x => !x.IsRented).ToList());
        }

        // GET /api/equipment/rented
        [HttpGet("rented")]
        public IActionResult GetRented()
        {
            var items = eqiStor.Load();
            return Ok(items.Where(x => x.IsRented).ToList());
        }

        // GET /api/equipment/search?category=VR
        [HttpGet("search")]
        public IActionResult Search([FromQuery] string? category)
        {
            var items = eqiStor.Load();
            if (string.IsNullOrWhiteSpace(category))
                return Ok(items);

            var result = items
                .Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return Ok(result);
        }

        // GET /api/equipment/filter?maxPrice=1000
        [HttpGet("filter")]
        public IActionResult Filter([FromQuery] decimal maxPrice)
        {
            var items = eqiStor.Load();
            var result = items
                .Where(x => !x.IsRented && x.PricePerDay <= maxPrice)
                .ToList();
            return Ok(result);
        }

        // POST /api/equipment
        [HttpPost]
        public IActionResult Create([FromBody] Eqipment item)
        {
            if (string.IsNullOrWhiteSpace(item.Title) ||
                string.IsNullOrWhiteSpace(item.Category) ||
                string.IsNullOrWhiteSpace(item.SerialNumber) ||
                item.PricePerDay <= 0)
            {
                return BadRequest("Заполните название, категорию, серийный номер и укажите цену больше 0.");
            }

            var items = eqiStor.Load();

            if (items.Any(x => x.SerialNumber.Equals(item.SerialNumber, StringComparison.OrdinalIgnoreCase)))
                return Conflict("Устройство с таким серийным номером уже существует.");

            item.Id = items.Count == 0 ? 1 : items.Max(x => x.Id) + 1;
            item.IsRented = false;
            item.Renter = "";
            item.RentalDays = 0;

            items.Add(item);
            eqiStor.Save(items);

            return Created($"/api/equipment/{item.Id}", item);
        }

        // PUT /api/equipment/{id}
        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] Eqipment updated)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound("Устройство не найдено.");

            if (item.IsRented)
                return Conflict("Нельзя редактировать устройство, которое находится в аренде.");

            if (string.IsNullOrWhiteSpace(updated.Title) ||
                string.IsNullOrWhiteSpace(updated.Category) ||
                string.IsNullOrWhiteSpace(updated.SerialNumber) ||
                updated.PricePerDay <= 0)
            {
                return BadRequest("Некорректные данные устройства.");
            }

            if (items.Any(x => x.Id != id && x.SerialNumber.Equals(updated.SerialNumber, StringComparison.OrdinalIgnoreCase)))
                return Conflict("Серийный номер уже используется другим устройством.");

            item.Title = updated.Title;
            item.Category = updated.Category;
            item.SerialNumber = updated.SerialNumber;
            item.PricePerDay = updated.PricePerDay;

            eqiStor.Save(items);
            return Ok(item);
        }

        // DELETE /api/equipment/{id}
        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound("Устройство не найдено.");

            if (item.IsRented)
                return Conflict("Нельзя удалить устройство, которое сейчас выдано арендатору.");

            items.Remove(item);
            eqiStor.Save(items);

            return NoContent();
        }

        // POST /api/equipment/{id}/rent
        [HttpPost("{id:int}/rent")]
        public IActionResult Rent(int id, [FromBody] RentRequest request)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound("Устройство не найдено.");

            if (item.IsRented)
                return Conflict("Устройство уже выдано в аренду.");

            if (string.IsNullOrWhiteSpace(request.Renter) || request.Days < 1 || request.Days > 30)
                return BadRequest("Укажите ФИО арендатора и срок аренды от 1 до 30 дней.");

            item.IsRented = true;
            item.Renter = request.Renter;
            item.RentalDays = request.Days;

            eqiStor.Save(items);

            return Ok(new
            {
                Title = item.Title,
                Renter = item.Renter,
                Days = item.RentalDays,
                TotalCost = item.PricePerDay * item.RentalDays
            });
        }

        // POST /api/equipment/{id}/return
        [HttpPost("{id:int}/return")]
        public IActionResult Return(int id)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound("Устройство не найдено.");

            if (!item.IsRented)
                return Conflict("Устройство уже находится на складе (не в аренде).");

            item.IsRented = false;
            item.Renter = "";
            item.RentalDays = 0;

            eqiStor.Save(items);

            return Ok(new { Message = $"Устройство '{item.Title}' успешно возвращено." });
        }

        // GET /api/equipment/statistics (Дополнительное задание)
        [HttpGet("statistics")]
        public IActionResult GetStatistics()
        {
            var items = eqiStor.Load();

            int totalCount = items.Count;
            int availableCount = items.Count(x => !x.IsRented);
            int rentedCount = items.Count(x => x.IsRented);
            decimal averagePrice = totalCount == 0 ? 0 : Math.Round(items.Average(x => x.PricePerDay), 2);

            string? mostExpensiveAvailable = items
                .Where(x => !x.IsRented)
                .OrderByDescending(x => x.PricePerDay)
                .FirstOrDefault()?.Title;

            decimal totalCurrentRentalsCost = items
                .Where(x => x.IsRented)
                .Sum(x => x.PricePerDay * x.RentalDays);

            return Ok(new
            {
                TotalCount = totalCount,
                AvailableCount = availableCount,
                RentedCount = rentedCount,
                AveragePricePerDay = averagePrice,
                MostExpensiveAvailableDevice = mostExpensiveAvailable,
                TotalCurrentRentalsCost = totalCurrentRentalsCost
            });
        }
    }
}
