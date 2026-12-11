namespace GroceryAppy.Models;

public class PagedApiResponse<T>
{
    public List<T> Items { get; set; } = [];
    public long TotalRecords { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}