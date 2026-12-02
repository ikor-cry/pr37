
using pr37.Models;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
namespace pr37.Storage
{
    public static class eqiStor
    {
        private const string FilePath = "json.json";

        public static List<Eqipment> Load()
        {
            if (!File.Exists(FilePath))
                return new List<Eqipment>();

            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<List<Eqipment>>(json) ?? new List<Eqipment>();
        }

        public static void Save(List<Eqipment> items)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };
            string json = JsonSerializer.Serialize(items, options);
            File.WriteAllText(FilePath, json);
        }
    }
}
