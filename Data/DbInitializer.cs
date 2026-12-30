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

        // 2b. Tạo nội dung Phả ký & Tộc ước mẫu nếu dòng họ chưa có (không ghi đè nội dung đã có)
        if (!await context.ClanInfos.AnyAsync())
        {
            context.ClanInfos.Add(new ClanInfo
            {
                ClanName = "Dòng họ Nguyễn",
                AncestorName = "Nguyễn Văn Khởi (Tự Phúc Đức)",
                HomeAddress = "Từ đường họ Nguyễn – Đồi Thông, Nam Định",
                PhaKy = """
                    <p>Dòng họ Nguyễn chúng ta khởi nghiệp từ cụ <strong>Nguyễn Văn Khởi</strong> (tự Phúc Đức), sinh năm Canh Thân 1920 tại làng Đồi Thông, huyện Nam Trực, tỉnh Nam Định. Cụ là người cần cù, liêm chính, một đời chăm lo cho gia đình và dòng tộc, luôn dạy con cháu rằng: <em>“Chữ Hiếu đứng đầu, chữ Tín làm gốc.”</em></p>
                    <h3>Nguồn gốc và truyền thống</h3>
                    <p>Trải qua gần một thế kỷ, dòng họ đã sinh ra ba thế hệ nối tiếp nhau, gìn giữ nề nếp gia phong, tôn trọng bề trên, thương yêu con trẻ và luôn nhớ về cội nguồn. Mỗi dịp giỗ chạp, con cháu trong họ dù ở nơi đâu đều trở về từ đường thắp hương tưởng nhớ tổ tiên.</p>
                    <blockquote>Uống nước nhớ nguồn – ăn quả nhớ kẻ trồng cây.</blockquote>
                    <p>Cuốn phả ký này được Ban quản trị dòng họ biên soạn nhằm lưu truyền cho con cháu đời sau hiểu rõ nguồn gốc, truyền thống và trách nhiệm gìn giữ gia phong.</p>
                    """,
                TocUoc = """
                    <p>Tộc ước của dòng họ Nguyễn được lập ra để mọi thành viên cùng nhau giữ gìn nền nếp, đoàn kết và vun đắp tình thân.</p>
                    <h3>Điều 1 – Hiếu thuận với tổ tiên, ông bà, cha mẹ</h3>
                    <p>Mỗi thành viên phải sống hiếu thuận, kính trọng bề trên, phụng dưỡng ông bà cha mẹ khi tuổi già và thường xuyên hương khói, tưởng nhớ tổ tiên trong những ngày giỗ, ngày Tết.</p>
                    <h3>Điều 2 – Gìn giữ nề nếp gia phong</h3>
                    <ul>
                    <li>Sống chân thật, liêm chính, trọng chữ tín và giữ gìn phẩm chất trong sạch của dòng họ.</li>
                    <li>Không rượu chè, cờ bạc, không làm điều trái pháp luật, trái đạo lý.</li>
                    <li>Hôn nhân phải dựa trên tình yêu thương, chung thủy và tôn trọng lẫn nhau.</li>
                    </ul>
                    <h3>Điều 3 – Thương yêu, đùm bọc nhau</h3>
                    <p>Anh em trong họ phải yêu thương, đoàn kết, giúp đỡ nhau khi khó khăn, hoạn nạn; chung tay chăm lo việc học hành của con cháu và giữ gìn nhà thờ họ khang trang, sạch đẹp.</p>
                    <h3>Điều 4 – Khuyến học, khuyến tài</h3>
                    <p>Dòng họ khuyến khích con cháu học tập, tu dưỡng đạo đức, lập nghiệp chân chính; hằng năm khen thưởng những cháu có thành tích xuất sắc trong học tập và lao động.</p>
                    <blockquote>Một cây làm chẳng nên non – Ba cây chụm lại nên hòn núi cao.</blockquote>
                    """,
                LichSu = """
                    <p>Dòng họ Nguyễn hình thành tại làng Đồi Thông từ những năm đầu thế kỷ XX, gắn liền với cuộc đời lập nghiệp của cụ Thủy tổ Nguyễn Văn Khởi.</p>
                    <p>Qua bao thăng trầm của lịch sử, con cháu dòng họ vẫn một lòng giữ gìn gia phong, nhiều người thành đạt trên các lĩnh vực giáo dục, y tế, kinh doanh và luôn hướng về quê hương, dòng tộc.</p>
                    """,
                UpdatedAt = DateTime.Now
            });
            await context.SaveChangesAsync();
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

        var chauUt = new Person
        {
            FullName = "Nguyễn Thị Ngọc Hân",
            Gender = "Nữ",
            Generation = 3,
            BirthDate = new DateTime(1990, 9, 9),
            IsAlive = true,
            Phone = "0966778899",
            Address = "Quận 3, TP. Hồ Chí Minh",
            Biography = "Con gái út của ông Nguyễn Văn Quang, hiện là giảng viên đại học.",
            PrivateNotes = "Ghi chú riêng: đang định cư ở nước ngoài, liên hệ qua bà Phạm Thị Mai."
        };

        context.Persons.AddRange(cuThuyTo, cuBa, ongTruong, baTruong, ongThu, baThu, chauDichTon, chauGai, chauThu, chauUt);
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
            new ParentChild { ChildId = chauThu.Id, FatherId = ongThu.Id, MotherId = baThu.Id, RelationType = "Con ruột", BirthOrder = 1 },
            new ParentChild { ChildId = chauUt.Id, FatherId = ongThu.Id, MotherId = baThu.Id, RelationType = "Con ruột", BirthOrder = 2 }
        );

        await context.SaveChangesAsync();
    }
}
