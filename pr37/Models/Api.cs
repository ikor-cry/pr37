namespace pr37.Models
{
    public class Api<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public T? Data { get; set; }

        public static Api<T> Ok(T data, string message) =>
            new() { Success = true, Message = message, Data = data };

        public static Api<T> Fail(string message) =>
            new() { Success = false, Message = message, Data = default };
    }
}
