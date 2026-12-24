using EvButcesi.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EvButcesi.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.EnsureCreatedAsync();

        // Mevcut veritabanları için yeni sütunları güvenle ekle
        await context.Database.ExecuteSqlRawAsync(@"
            IF COL_LENGTH('Categories', 'MonthlyLimit') IS NULL
                ALTER TABLE Categories ADD MonthlyLimit decimal(18,2) NULL;
            IF COL_LENGTH('Transactions', 'InstallmentIndex') IS NULL
                ALTER TABLE Transactions ADD InstallmentIndex int NOT NULL DEFAULT 1;
            IF COL_LENGTH('Transactions', 'InstallmentTotal') IS NULL
                ALTER TABLE Transactions ADD InstallmentTotal int NOT NULL DEFAULT 1;
            IF COL_LENGTH('SavingsGoals', 'Quantity') IS NULL
                ALTER TABLE SavingsGoals ADD Quantity decimal(18,4) NOT NULL DEFAULT 0;
            IF COL_LENGTH('Transactions', 'AssetType') IS NULL
                ALTER TABLE Transactions ADD AssetType nvarchar(40) NULL;
            IF COL_LENGTH('Transactions', 'AssetQuantity') IS NULL
                ALTER TABLE Transactions ADD AssetQuantity decimal(18,4) NULL;
            IF OBJECT_ID('ShoppingItems', 'U') IS NULL
            CREATE TABLE ShoppingItems (
                Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                HouseholdId int NOT NULL,
                CreatedByUserId nvarchar(450) NOT NULL,
                CategoryId int NOT NULL,
                Title nvarchar(160) NOT NULL,
                EstimatedAmount decimal(18,2) NOT NULL,
                ActualAmount decimal(18,2) NULL,
                Priority nvarchar(20) NOT NULL DEFAULT 'Orta',
                Notes nvarchar(300) NULL,
                IsPurchased bit NOT NULL DEFAULT 0,
                PurchasedAtUtc datetime2 NULL,
                CreatedAtUtc datetime2 NOT NULL DEFAULT GETUTCDATE(),
                CONSTRAINT FK_ShoppingItems_Households FOREIGN KEY (HouseholdId) REFERENCES Households(Id) ON DELETE CASCADE,
                CONSTRAINT FK_ShoppingItems_Users FOREIGN KEY (CreatedByUserId) REFERENCES AspNetUsers(Id),
                CONSTRAINT FK_ShoppingItems_Categories FOREIGN KEY (CategoryId) REFERENCES Categories(Id)
            );
            IF OBJECT_ID('QuickTemplates', 'U') IS NULL
            CREATE TABLE QuickTemplates (
                Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                HouseholdId int NOT NULL,
                CategoryId int NOT NULL,
                Title nvarchar(120) NOT NULL,
                Amount decimal(18,2) NOT NULL,
                Type int NOT NULL DEFAULT 2,
                Scope int NOT NULL DEFAULT 1,
                PaymentMethod nvarchar(40) NOT NULL DEFAULT 'Kart',
                CreatedAtUtc datetime2 NOT NULL DEFAULT GETUTCDATE(),
                CONSTRAINT FK_QuickTemplates_Households FOREIGN KEY (HouseholdId) REFERENCES Households(Id) ON DELETE CASCADE,
                CONSTRAINT FK_QuickTemplates_Categories FOREIGN KEY (CategoryId) REFERENCES Categories(Id)
            );
            IF OBJECT_ID('RateAlerts', 'U') IS NULL
            CREATE TABLE RateAlerts (
                Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                HouseholdId int NOT NULL,
                AssetCode nvarchar(20) NOT NULL,
                Condition nvarchar(10) NOT NULL,
                TargetPrice decimal(18,2) NOT NULL,
                IsActive bit NOT NULL DEFAULT 1,
                CreatedAtUtc datetime2 NOT NULL DEFAULT GETUTCDATE(),
                CONSTRAINT FK_RateAlerts_Households FOREIGN KEY (HouseholdId) REFERENCES Households(Id) ON DELETE CASCADE
            );
        ");

        if (await context.Households.AnyAsync())
            return;

        var household = new Household
        {
            Name = "Bizim Ev Bütçesi",
            InviteCode = "EVIMIZ2026",
            MonthlySpendingLimit = 45000m
        };
        context.Households.Add(household);
        await context.SaveChangesAsync();

        var ben = new ApplicationUser
        {
            UserName = "ben@evbutcesi.local",
            Email = "ben@evbutcesi.local",
            EmailConfirmed = true,
            DisplayName = "Ben",
            AvatarColor = "#0ea5e9",
            HouseholdId = household.Id
        };
        await userManager.CreateAsync(ben, "EvButcesi123!");

        var esim = new ApplicationUser
        {
            UserName = "esim@evbutcesi.local",
            Email = "esim@evbutcesi.local",
            EmailConfirmed = true,
            DisplayName = "Eşim",
            AvatarColor = "#ec4899",
            HouseholdId = household.Id
        };
        await userManager.CreateAsync(esim, "EvButcesi123!");

        var categories = new List<Category>
        {
            // Gelirler
            new() { HouseholdId = household.Id, Name = "Maaş", Type = TransactionType.Income, Icon = "Briefcase", Color = "#10b981", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Ek Gelir / Prim", Type = TransactionType.Income, Icon = "TrendingUp", Color = "#059669", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Kira / Yatırım Geliri", Type = TransactionType.Income, Icon = "Landmark", Color = "#14b8a6", IsDefault = true },

            // Harcamalar
            new() { HouseholdId = household.Id, Name = "Market & Mutfak", Type = TransactionType.Expense, Icon = "ShoppingCart", Color = "#f97316", MonthlyLimit = 10000m, IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Yeme & İçme", Type = TransactionType.Expense, Icon = "Utensils", Color = "#ef4444", MonthlyLimit = 5000m, IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Ulaşım & Yakıt", Type = TransactionType.Expense, Icon = "Car", Color = "#3b82f6", MonthlyLimit = 4000m, IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Giyim & Kişisel", Type = TransactionType.Expense, Icon = "ShoppingBag", Color = "#a855f7", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Sağlık", Type = TransactionType.Expense, Icon = "HeartPulse", Color = "#ec4899", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Sosyal & Eğlence", Type = TransactionType.Expense, Icon = "Sparkles", Color = "#eab308", IsDefault = true },

            // Sabit Masraflar / Faturalar
            new() { HouseholdId = household.Id, Name = "Kira & Aidat", Type = TransactionType.FixedCost, Icon = "Home", Color = "#6366f1", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Elektrik / Su / Doğalgaz", Type = TransactionType.FixedCost, Icon = "Zap", Color = "#f59e0b", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "İnternet & Telefon", Type = TransactionType.FixedCost, Icon = "Wifi", Color = "#06b6d4", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Kredi & Taksitler", Type = TransactionType.FixedCost, Icon = "CreditCard", Color = "#64748b", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Abonelikler", Type = TransactionType.FixedCost, Icon = "Repeat", Color = "#8b5cf6", IsDefault = true },

            // Birikimler
            new() { HouseholdId = household.Id, Name = "Altın / Döviz", Type = TransactionType.Savings, Icon = "Coins", Color = "#eab308", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Vadeli / Fon", Type = TransactionType.Savings, Icon = "PiggyBank", Color = "#10b981", IsDefault = true },
            new() { HouseholdId = household.Id, Name = "Acil Durum Fonu", Type = TransactionType.Savings, Icon = "ShieldCheck", Color = "#0ea5e9", IsDefault = true }
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        int CatId(string name) => categories.First(c => c.Name == name).Id;

        var goalAcil = new SavingsGoal
        {
            HouseholdId = household.Id,
            Title = "Acil Durum Fonu",
            TargetAmount = 150000m,
            CurrentAmount = 62000m,
            AssetType = "Fon",
            Color = "#0ea5e9",
            TargetDate = DateTime.Today.AddMonths(8)
        };
        var goalTatil = new SavingsGoal
        {
            HouseholdId = household.Id,
            Title = "Yaz Tatili Birikimi",
            TargetAmount = 60000m,
            CurrentAmount = 24500m,
            AssetType = "TL",
            Color = "#10b981",
            TargetDate = DateTime.Today.AddMonths(6)
        };
        var goalAltin = new SavingsGoal
        {
            HouseholdId = household.Id,
            Title = "Uzun Vadeli Altın Sepeti",
            TargetAmount = 250000m,
            CurrentAmount = 95000m,
            AssetType = "Altın",
            Color = "#eab308",
            TargetDate = DateTime.Today.AddMonths(18)
        };
        context.SavingsGoals.AddRange(goalAcil, goalTatil, goalAltin);
        await context.SaveChangesAsync();

        var now = DateTime.Today;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        context.RecurringBills.AddRange(
            new RecurringBill
            {
                HouseholdId = household.Id,
                CategoryId = CatId("Kira & Aidat"),
                Title = "Ev Kirası & Aidat",
                ExpectedAmount = 18500m,
                DueDayOfMonth = 5,
                LastPaidYear = now.Year,
                LastPaidMonth = now.Month
            },
            new RecurringBill
            {
                HouseholdId = household.Id,
                CategoryId = CatId("Elektrik / Su / Doğalgaz"),
                Title = "Elektrik Faturası",
                ExpectedAmount = 1150m,
                DueDayOfMonth = 18
            },
            new RecurringBill
            {
                HouseholdId = household.Id,
                CategoryId = CatId("Elektrik / Su / Doğalgaz"),
                Title = "Doğalgaz Faturası",
                ExpectedAmount = 1950m,
                DueDayOfMonth = 22
            },
            new RecurringBill
            {
                HouseholdId = household.Id,
                CategoryId = CatId("İnternet & Telefon"),
                Title = "Ev İnterneti + Mobil Hatlar",
                ExpectedAmount = 1280m,
                DueDayOfMonth = 15,
                LastPaidYear = now.Year,
                LastPaidMonth = now.Month
            }
        );

        var seedTransactions = new List<FinancialTransaction>
        {
            // Bu ay gelirler
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Maaş"), Type = TransactionType.Income, Scope = TransactionScope.Shared, Title = "Aylık Maaş (Ben)", Amount = 52000m, TransactionDate = monthStart.AddDays(1), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Maaş"), Type = TransactionType.Income, Scope = TransactionScope.Shared, Title = "Aylık Maaş (Eşim)", Amount = 46000m, TransactionDate = monthStart.AddDays(2), PaymentMethod = "Havale/EFT" },

            // Bu ay masraflar
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Kira & Aidat"), Type = TransactionType.FixedCost, Scope = TransactionScope.Shared, Title = "Ev Kirası & Aidat", Amount = 18500m, TransactionDate = monthStart.AddDays(4), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("İnternet & Telefon"), Type = TransactionType.FixedCost, Scope = TransactionScope.Shared, Title = "Ev İnterneti + Mobil Hatlar", Amount = 1280m, TransactionDate = monthStart.AddDays(10), PaymentMethod = "Otomatik Ödeme" },

            // Bu ay harcamalar
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Market & Mutfak"), Type = TransactionType.Expense, Scope = TransactionScope.Shared, Title = "Haftalık Market Alışverişi", Amount = 3420m, TransactionDate = monthStart.AddDays(5), PaymentMethod = "Kart" },
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Ulaşım & Yakıt"), Type = TransactionType.Expense, Scope = TransactionScope.Shared, Title = "Akaryakıt", Amount = 2100m, TransactionDate = monthStart.AddDays(7), PaymentMethod = "Kart" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Yeme & İçme"), Type = TransactionType.Expense, Scope = TransactionScope.Shared, Title = "Hafta Sonu Akşam Yemeği", Amount = 1650m, TransactionDate = monthStart.AddDays(9), PaymentMethod = "Kart" },
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Giyim & Kişisel"), Type = TransactionType.Expense, Scope = TransactionScope.Personal, Title = "Kışlık Mont", Amount = 2890m, TransactionDate = monthStart.AddDays(11), PaymentMethod = "Kart" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Market & Mutfak"), Type = TransactionType.Expense, Scope = TransactionScope.Shared, Title = "Manav & Kasap", Amount = 1890m, TransactionDate = monthStart.AddDays(14), PaymentMethod = "Kart" },

            // Bu ay birikimler
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Altın / Döviz"), SavingsGoalId = goalAltin.Id, Type = TransactionType.Savings, Scope = TransactionScope.Shared, Title = "Gram Altın Alımı", Amount = 12000m, TransactionDate = monthStart.AddDays(3), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Vadeli / Fon"), SavingsGoalId = goalTatil.Id, Type = TransactionType.Savings, Scope = TransactionScope.Shared, Title = "Yaz Tatili Fon Aktarımı", Amount = 7500m, TransactionDate = monthStart.AddDays(6), PaymentMethod = "Havale/EFT" },

            // Geçen ay özet verileri (grafik için)
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Maaş"), Type = TransactionType.Income, Scope = TransactionScope.Shared, Title = "Geçen Ay Maaş (Ben)", Amount = 52000m, TransactionDate = monthStart.AddMonths(-1).AddDays(1), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Maaş"), Type = TransactionType.Income, Scope = TransactionScope.Shared, Title = "Geçen Ay Maaş (Eşim)", Amount = 46000m, TransactionDate = monthStart.AddMonths(-1).AddDays(2), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Kira & Aidat"), Type = TransactionType.FixedCost, Scope = TransactionScope.Shared, Title = "Kira & Faturalar", Amount = 22400m, TransactionDate = monthStart.AddMonths(-1).AddDays(5), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Market & Mutfak"), Type = TransactionType.Expense, Scope = TransactionScope.Shared, Title = "Geçen Ay Market & Yaşam", Amount = 16800m, TransactionDate = monthStart.AddMonths(-1).AddDays(12), PaymentMethod = "Kart" },
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Acil Durum Fonu"), SavingsGoalId = goalAcil.Id, Type = TransactionType.Savings, Scope = TransactionScope.Shared, Title = "Acil Durum Fonu Katkısı", Amount = 18000m, TransactionDate = monthStart.AddMonths(-1).AddDays(4), PaymentMethod = "Havale/EFT" },

            // 2 ay önce
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Maaş"), Type = TransactionType.Income, Scope = TransactionScope.Shared, Title = "2 Ay Önce Maaşlar", Amount = 94000m, TransactionDate = monthStart.AddMonths(-2).AddDays(2), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = ben.Id, CategoryId = CatId("Kira & Aidat"), Type = TransactionType.FixedCost, Scope = TransactionScope.Shared, Title = "Sabit Masraflar", Amount = 21500m, TransactionDate = monthStart.AddMonths(-2).AddDays(5), PaymentMethod = "Havale/EFT" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Market & Mutfak"), Type = TransactionType.Expense, Scope = TransactionScope.Shared, Title = "Genel Harcamalar", Amount = 19200m, TransactionDate = monthStart.AddMonths(-2).AddDays(10), PaymentMethod = "Kart" },
            new() { HouseholdId = household.Id, UserId = esim.Id, CategoryId = CatId("Altın / Döviz"), SavingsGoalId = goalAltin.Id, Type = TransactionType.Savings, Scope = TransactionScope.Shared, Title = "Altın Birikimi", Amount = 15000m, TransactionDate = monthStart.AddMonths(-2).AddDays(4), PaymentMethod = "Havale/EFT" }
        };

        context.Transactions.AddRange(seedTransactions);
        await context.SaveChangesAsync();
    }
}
