using System.Text.Json.Serialization;

namespace GroceryAppy.Models;

public class ApiResponse<T>
{
    public bool Status { get; set; } = false;
    public string Message { get; set; } = string.Empty;
    public T? Result { get; set; }
    
    [JsonIgnore]
    public int HttpStatusCode { get; set; } = 200;
}