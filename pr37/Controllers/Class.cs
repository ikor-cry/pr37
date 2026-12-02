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
            var items = eqiStor.Load();
            return Ok(Api<List<Eqipment>>.Ok(items, "Список оборудования получен"));
        }

        // GET /api/equipment/{id}
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound(Api<Eqipment>.Fail("Оборудование не найдено"));

            return Ok(Api<Eqipment>.Ok(item, "Оборудование найдено"));
        }

        // Свободное оборудование
        [HttpGet("available")]
        public IActionResult GetAvailable()
        {
            var items = eqiStor.Load();
            var result = items.Where(x => !x.IsRented).ToList();
            return Ok(Api<List<Eqipment>>.Ok(result, "Список свободного оборудования"));
        }

        // Арендованное оборудование
        [HttpGet("rented")]
        public IActionResult GetRented()
        {
            var items = eqiStor.Load();
            var result = items.Where(x => x.IsRented).ToList();
            return Ok(Api<List<Eqipment>>.Ok(result, "Список арендованного оборудования"));
        }

        // Поиск по названию
        [HttpGet("search")]
        public IActionResult Search(string? name)
        {
            var items = eqiStor.Load();
            if (!string.IsNullOrEmpty(name))
            {
                items = items.Where(x => x.Title.ToLower().Contains(name.ToLower())).ToList();
            }
            return Ok(Api<List<Eqipment>>.Ok(items, "Поиск выполнен"));
        }

        // Фильтрация
        [HttpGet("filter")]
        public IActionResult Filter(string? category, decimal? maxPrice)
        {
            var items = eqiStor.Load();

            if (!string.IsNullOrEmpty(category))
                items = items.Where(x => x.Category.ToLower() == category.ToLower()).ToList();

            if (maxPrice != null)
                items = items.Where(x => x.PricePerDay <= maxPrice).ToList();

            return Ok(Api<List<Eqipment>>.Ok(items, "Фильтрация выполнена"));
        }

        // Добавление нового устройства
        [HttpPost]
        public IActionResult Create(Eqipment item)
        {
            if (string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.SerialNumber))
                return BadRequest(Api<Eqipment>.Fail("Заполните название и серийный номер"));

            if (item.PricePerDay <= 0)
                return BadRequest(Api<Eqipment>.Fail("Цена должна быть больше 0"));

            var items = eqiStor.Load();

            if (items.Any(x => x.SerialNumber == item.SerialNumber))
                return Conflict(Api<Eqipment>.Fail("Такой серийный номер уже есть"));

            item.Id = items.Count > 0 ? items.Max(x => x.Id) + 1 : 1;
            item.IsRented = false;

            items.Add(item);
            eqiStor.Save(items);

            return Created($"/api/equipment/{item.Id}",
                Api<Eqipment>.Ok(item, "Оборудование добавлено"));
        }

        // Редактирование устройства
        [HttpPut("{id}")]
        public IActionResult Update(int id, Eqipment updatedItem)
        {
            if (updatedItem.PricePerDay <= 0)
                return BadRequest(Api<Eqipment>.Fail("Цена должна быть больше 0"));

            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound(Api<Eqipment>.Fail("Оборудование не найдено"));

            if (item.IsRented)
                return Conflict(Api<Eqipment>.Fail("Нельзя менять арендованное устройство"));

            if (items.Any(x => x.Id != id && x.SerialNumber == updatedItem.SerialNumber))
                return Conflict(Api<Eqipment>.Fail("Такой серийный номер уже занят"));

            item.Title = updatedItem.Title;
            item.Category = updatedItem.Category;
            item.SerialNumber = updatedItem.SerialNumber;
            item.PricePerDay = updatedItem.PricePerDay;

            eqiStor.Save(items);

            return Ok(Api<Eqipment>.Ok(item, "Данные обновлены"));
        }

        // Удаление
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound(Api<object>.Fail("Оборудование не найдено"));

            if (item.IsRented)
                return Conflict(Api<object>.Fail("Нельзя удалить оборудование в аренде"));

            items.Remove(item);
            eqiStor.Save(items);

            return Ok(new Api<object>
            {
                Success = true,
                Message = "Оборудование удалено",
                Data = null
            });
        }

        // Выдача в аренду
        [HttpPost("{id}/rent")]
        public IActionResult Rent(int id, int days = 1)
        {
            if (days <= 0)
                return BadRequest(Api<object>.Fail("Количество дней должно быть больше 0"));

            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound(Api<object>.Fail("Оборудование не найдено"));

            if (item.IsRented)
                return Conflict(Api<object>.Fail("Оборудование уже в аренде"));

            item.IsRented = true;
            eqiStor.Save(items);

            var rentData = new
            {
                Id = item.Id,
                Name = item.Title,
                Days = days,
                TotalPrice = item.PricePerDay * days
            };

            return Ok(Api<object>.Ok(rentData, "Оборудование выдано"));
        }

        // Возврат из аренды
        [HttpPost("{id}/return")]
        public IActionResult Return(int id)
        {
            var items = eqiStor.Load();
            var item = items.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound(Api<object>.Fail("Оборудование не найдено"));

            if (!item.IsRented)
                return Conflict(Api<object>.Fail("Оборудование не было в аренде"));

            item.IsRented = false;
            eqiStor.Save(items);

            return Ok(new Api<object>
            {
                Success = true,
                Message = "Оборудование возвращено",
                Data = null
            });
        }
    }
}