using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Notix.Api.Data;
using Notix.Api.Models.Entities;
using Notix.Api.Models.Enums;

namespace Notix.Tests.Helpers;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection;

    public NotixDbContext Context { get; }

    public TestDatabase()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        DbContextOptions<NotixDbContext> options = new DbContextOptionsBuilder<NotixDbContext>()
            .UseSqlite(connection)
            .Options;

        Context = new NotixDbContext(options);
        Context.Database.EnsureCreated();
    }

    public User AddUser(string email, UserRole role)
    {
        User user = new User
        {
            Email = email,
            DisplayName = "Test user",
            PasswordHash = "not-used",
            Role = role
        };

        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    public Subject AddSubject()
    {
        University university = new University { Name = "Transilvania University", City = "Brasov" };
        Faculty faculty = new Faculty { Name = "Mathematics and Computer Science", University = university };
        Subject subject = new Subject { Name = "Linear algebra", StudyYear = 1, Faculty = faculty };

        Context.Subjects.Add(subject);
        Context.SaveChanges();
        return subject;
    }

    public Category AddCategory()
    {
        Category category = new Category { Name = "Course notes", Slug = "course-notes" };
        Context.Categories.Add(category);
        Context.SaveChanges();
        return category;
    }

    public Material AddMaterial(User seller, string title, MaterialStatus status)
    {
        Material material = new Material
        {
            Seller = seller,
            Subject = AddSubjectIfMissing(),
            Category = AddCategoryIfMissing(),
            Title = title,
            Description = "Complete notes for the whole semester, with solved examples.",
            Price = 2499,
            PageCount = 10,
            FileSizeBytes = 1000,
            PdfFileName = "existing.pdf",
            CoverFileName = "existing.jpg",
            Status = status
        };

        Context.Materials.Add(material);
        Context.SaveChanges();
        return material;
    }

    public Order AddOrder(User buyer, Material material, OrderStatus status, string sessionId)
    {
        Order order = new Order
        {
            Buyer = buyer,
            Status = status,
            StripeSessionId = sessionId
        };

        if (status == OrderStatus.Paid)
        {
            order.PaidAt = DateTime.UtcNow;
        }

        order.Items.Add(new OrderItem { Material = material, UnitPrice = material.Price });
        Context.Orders.Add(order);
        Context.SaveChanges();
        return order;
    }

    private Subject AddSubjectIfMissing()
    {
        Subject? subject = Context.Subjects.FirstOrDefault();
        if (subject != null)
        {
            return subject;
        }

        return AddSubject();
    }

    private Category AddCategoryIfMissing()
    {
        Category? category = Context.Categories.FirstOrDefault();
        if (category != null)
        {
            return category;
        }

        return AddCategory();
    }

    public void Dispose()
    {
        Context.Dispose();
        connection.Dispose();
    }
}
