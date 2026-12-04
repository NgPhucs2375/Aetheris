using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Infrastructure.Persistence;

public static class CategorySeeder
{
    public static void SeedIfEmpty(ApplicationDbContext context)
    {
        if (context.Categories.Any())
        {
            return;
        }

        context.Categories.AddRange(
            new Category { Name = "Ăn uống", Type = TransactionType.Expense, MonthlyLimit = 3000000m, ColorHex = "#F04438" },
            new Category { Name = "Di chuyển", Type = TransactionType.Expense, MonthlyLimit = 1000000m, ColorHex = "#F79009" },
            new Category { Name = "Học tập", Type = TransactionType.Expense, MonthlyLimit = 1500000m, ColorHex = "#6C5CE7" },
            new Category { Name = "Mua sắm", Type = TransactionType.Expense, ColorHex = "#12B76A" },
            new Category { Name = "Lương", Type = TransactionType.Income, ColorHex = "#0BA5EC" });
        context.SaveChanges();
    }
}
