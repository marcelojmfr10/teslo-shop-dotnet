namespace TesloShop.Api.Common.Data;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<string> Roles { get; set; } = ["user"];
    public List<Product> Products { get; set; } = [];
}

public class Product
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public double Price { get; set; }
    public string? Description { get; set; }
    public string Slug { get; set; } = "";
    public int Stock { get; set; }
    public List<string> Sizes { get; set; } = [];
    public string Gender { get; set; } = "";
    public List<string> Tags { get; set; } = [];
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public List<ProductImage> Images { get; set; } = [];
}

public class ProductImage
{
    public int Id { get; set; }
    public string Url { get; set; } = "";
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
}
