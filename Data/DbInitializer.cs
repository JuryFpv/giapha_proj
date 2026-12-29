using GiaPhaWeb.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        await context.Database.MigrateAsync();

        // 1. Tạo 3 Roles chuẩn
        string[] roles = { "Admin", "Member", "Guest" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Tạo tài khoản Admin mặc định (Email: admin@giapha.vn | Pass: Admin@123)
        const string adminEmail = "admin@giapha.vn";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var adminUser = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, "Admin@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // 3. Nếu đã có dữ liệu gia phả thì dừng lại
        if (await context.Persons.AnyAsync())
            return;

        // 4. Tạo dữ liệu mẫu 3 đời (10 thành viên)
        var cuThuyTo = new Person
        {
            FullName = "Nguyễn Văn Khởi",
            OtherName = "Tự Phúc Đức",
            Gender = "Nam",
            Generation = 1,
            BirthDate = new DateTime(1920, 5, 10),
            DeathDateSolar = new DateTime(1995, 8, 20),
            DeathDateLunarDay = 25,
            DeathDateLunarMonth = 7,
            IsLeapMonth = false,
            IsAlive = false,
            BurialPlace = "Nghĩa trang quê nhà - Đồi Thông",
            Biography = "Cụ Thủy tổ lập nghiệp tại làng, cả đời cần cù liêm chính, dạy con cháu trọng chữ Hiếu."
        };

        var cuBa = new Person
        {
            FullName = "Trần Thị Tâm",
            OtherName = "Hiệu Từ Hạnh",
            Gender = "Nữ",
            Generation = 1,
            BirthDate = new DateTime(1923, 3, 15),
            DeathDateSolar = new DateTime(2002, 11, 12),
            DeathDateLunarDay = 8,
            DeathDateLunarMonth = 10,
            IsLeapMonth = false,
            IsAlive = false,
            BurialPlace = "Nghĩa trang quê nhà - Đồi Thông",
            Biography = "Cụ bà tần tảo nuôi dạy 3 người con khôn lớn trong thời kỳ khó khăn."
        };

        // Đời 2
        var ongTruong = new Person
        {
            FullName = "Nguyễn Văn Minh",
            Gender = "Nam",
            Generation = 2,
            BirthDate = new DateTime(1948, 2, 14),
            DeathDateSolar = new DateTime(2020, 4, 5),
            DeathDateLunarDay = 13,
            DeathDateLunarMonth = 3,
            IsLeapMonth = false,
            IsAlive = false,
            Biography = "Con trưởng đời thứ 2, nguyên giáo viên trường làng."
        };

        var baTruong = new Person
        {
            FullName = "Lê Thị Lan",
            Gender = "Nữ",
            Generation = 2,
            BirthDate = new DateTime(1951, 9, 2),
            IsAlive = true,
            Phone = "0901234567",
            Address = "Số 12, Đường Lê Lợi, TP. Nam Định",
            Biography = "Vợ ông Nguyễn Văn Minh."
        };

        var ongThu = new Person
        {
            FullName = "Nguyễn Văn Quang",
            Gender = "Nam",
            Generation = 2,
            BirthDate = new DateTime(1955, 7, 20),
            IsAlive = true,
            Phone = "0912345678",
            Address = "Quận 3, TP. Hồ Chí Minh",
            Biography = "Con thứ hai đời thứ 2, lập nghiệp tại miền Nam."
        };

        var baThu = new Person
        {
            FullName = "Phạm Thị Mai",
            Gender = "Nữ",
            Generation = 2,
            BirthDate = new DateTime(1958, 12, 1),
            IsAlive = true,
            Phone = "0987654321",
            Address = "Quận 3, TP. Hồ Chí Minh"
        };

        // Đời 3
        var chauDichTon = new Person
        {
            FullName = "Nguyễn Hoàng Nam",
            Gender = "Nam",
            Generation = 3,
            BirthDate = new DateTime(1978, 6, 18),
            IsAlive = true,
            Phone = "0933112233",
            Address = "Quận Cầu Giấy, Hà Nội",
            Biography = "Cháu đích tôn, hiện đang giữ cuốn gia phả gốc của dòng họ."
        };

        var chauGai = new Person
        {
            FullName = "Nguyễn Thu Hà",
            Gender = "Nữ",
            Generation = 3,
            BirthDate = new DateTime(1982, 10, 25),
            IsAlive = true,
            Phone = "0944556677",
            Address = "TP. Đà Nẵng"
        };

        var chauThu = new Person
        {
            FullName = "Nguyễn Đức Anh",
            Gender = "Nam",
            Generation = 3,
            BirthDate = new DateTime(1986, 4, 12),
            IsAlive = true,
            Phone = "0955667788",
            Address = "Quận 7, TP. Hồ Chí Minh"
        };

        context.Persons.AddRange(cuThuyTo, cuBa, ongTruong, baTruong, ongThu, baThu, chauDichTon, chauGai, chauThu);
        await context.SaveChangesAsync();

        // 5. Thêm quan hệ Hôn nhân
        context.Marriages.AddRange(
            new Marriage { HusbandId = cuThuyTo.Id, WifeId = cuBa.Id, MarriageOrder = 1, Note = "Chính thất" },
            new Marriage { HusbandId = ongTruong.Id, WifeId = baTruong.Id, MarriageOrder = 1 },
            new Marriage { HusbandId = ongThu.Id, WifeId = baThu.Id, MarriageOrder = 1 }
        );

        // 6. Thêm quan hệ Cha Mẹ - Con cái
        context.ParentChild.AddRange(
            new ParentChild { ChildId = ongTruong.Id, FatherId = cuThuyTo.Id, MotherId = cuBa.Id, RelationType = "Con ruột", BirthOrder = 1 },
            new ParentChild { ChildId = ongThu.Id, FatherId = cuThuyTo.Id, MotherId = cuBa.Id, RelationType = "Con ruột", BirthOrder = 2 },
            new ParentChild { ChildId = chauDichTon.Id, FatherId = ongTruong.Id, MotherId = baTruong.Id, RelationType = "Con ruột", BirthOrder = 1 },
            new ParentChild { ChildId = chauGai.Id, FatherId = ongTruong.Id, MotherId = baTruong.Id, RelationType = "Con ruột", BirthOrder = 2 },
            new ParentChild { ChildId = chauThu.Id, FatherId = ongThu.Id, MotherId = baThu.Id, RelationType = "Con ruột", BirthOrder = 1 }
        );

        await context.SaveChangesAsync();
    }
}
