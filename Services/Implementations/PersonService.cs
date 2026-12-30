using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Models;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Services.Implementations;

public class PersonService(ApplicationDbContext db, IFamilyTreeService tree) : IPersonService
{
    private static bool CanReadSensitive(ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
        && (user.IsInRole("Admin") || user.IsInRole("Member"));

    private static void RequireAdmin(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true || !user.IsInRole("Admin"))
            throw new UnauthorizedAccessException();
    }

    public async Task<PersonListDto> ListAsync(ClaimsPrincipal viewer, string? search, int? generation, bool? isAlive, int page, CancellationToken ct = default)
    {
        const int pageSize = 15;
        var query = db.Persons.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (db.Database.GetDbConnection() is SqliteConnection sqlite)
            {
                // SQLite UPPER/LOWER/NOCASE only fold ASCII. Use a parameterized Unicode-aware
                // function so Vietnamese names (including Đ/đ) still search correctly.
                sqlite.CreateFunction<string, string, bool>("persons_name_contains",
                    (name, value) => name.Contains(value, StringComparison.OrdinalIgnoreCase), isDeterministic: true);
                query = db.Persons.FromSqlInterpolated($"SELECT * FROM Persons WHERE persons_name_contains(FullName, {term}) = 1").AsNoTracking();
            }
            else
            {
                term = term.ToUpperInvariant();
                query = query.Where(p => p.FullName.ToUpper().Contains(term));
            }
        }
        if (generation.HasValue) query = query.Where(p => p.Generation == generation);
        if (isAlive.HasValue) query = query.Where(p => p.IsAlive == isAlive);
        var count = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var sensitive = CanReadSensitive(viewer);
        return new PersonListDto
        {
            TotalCount = count, TotalPages = pages, PageNumber = page,
            Generations = await db.Persons.Select(p => p.Generation).Distinct().OrderBy(g => g).ToListAsync(ct),
            Items = await query.OrderBy(p => p.Generation).ThenBy(p => p.FullName).ThenBy(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(p => new PersonListItemDto
                {
                    Id = p.Id, FullName = p.FullName, Generation = p.Generation, Gender = p.Gender,
                    IsAlive = p.IsAlive, BirthYear = p.BirthDate.HasValue ? p.BirthDate.Value.Year : null,
                    BirthDate = p.IsAlive && !sensitive ? null : p.BirthDate,
                    Phone = p.IsAlive && !sensitive ? null : p.Phone,
                    Address = p.IsAlive && !sensitive ? null : p.Address,
                    SensitiveInfoHidden = p.IsAlive && !sensitive
                }).ToListAsync(ct)
        };
    }

    public async Task<PersonProfileDto?> GetProfileAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        var sensitive = CanReadSensitive(viewer);
        var person = await tree.GetPersonDetailAsync(id, sensitive, ct);
        if (person == null) return null;
        // Model explicitly labels private notes as Admin-only, including deceased persons.
        if (viewer.Identity?.IsAuthenticated != true || !viewer.IsInRole("Admin")) person.PrivateNotes = null;
        var links = await db.ParentChild.AsNoTracking().Where(x => x.ChildId == id)
            .Include(x => x.Father).Include(x => x.Mother).OrderBy(x => x.Id).ToListAsync(ct);
        var parents = new List<PersonRelationDto>();
        foreach (var link in links)
        {
            if (link.Father != null) parents.Add(new(link.Father.Id, link.Father.FullName, $"Cha — {link.RelationType}"));
            if (link.Mother != null) parents.Add(new(link.Mother.Id, link.Mother.FullName, $"Mẹ — {link.RelationType}"));
        }
        return new PersonProfileDto
        {
            Person = person, Parents = parents.Distinct().ToList(),
            MediaFiles = await db.MediaFiles.AsNoTracking().Where(m => m.PersonId == id && (sensitive || m.IsPublic))
                .OrderByDescending(m => m.UploadedAt).ThenBy(m => m.Id).Select(m => new MediaItemDto
                {
                    Id = m.Id, Title = m.Title, Description = m.Description, MediaType = m.MediaType,
                    FileUrl = m.FileUrl, ThumbnailUrl = m.ThumbnailUrl, IsPublic = m.IsPublic,
                    PersonId = m.PersonId, YearTaken = m.YearTaken
                }).ToListAsync(ct)
        };
    }

    public Task<List<PersonOptionDto>> GetOptionsAsync(int? excludeId, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        return db.Persons.AsNoTracking().Where(p => !excludeId.HasValue || p.Id != excludeId)
            .OrderBy(p => p.Generation).ThenBy(p => p.FullName).ThenBy(p => p.Id)
            .Select(p => new PersonOptionDto(p.Id, p.FullName, p.Gender, p.Generation)).ToListAsync(ct);
    }

    public async Task<PersonEditInput?> GetEditAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        var p = await db.Persons.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p == null) return null;
        var links = await db.ParentChild.AsNoTracking().Where(x => x.ChildId == id).OrderBy(x => x.Id).ToListAsync(ct);
        var marriages = await db.Marriages.AsNoTracking().Where(x => x.HusbandId == id || x.WifeId == id)
            .OrderBy(x => x.MarriageOrder).ThenBy(x => x.Id).ToListAsync(ct);
        var parent = links.FirstOrDefault();
        var marriage = marriages.FirstOrDefault();
        return new PersonEditInput
        {
            SettlementProvince = p.SettlementProvince, SettlementDistrict = p.SettlementDistrict,
            SettlementWard = p.SettlementWard, SettlementFormerName = p.SettlementFormerName,
            SettlementRegion = p.SettlementRegion, SettlementLatitude = p.SettlementLatitude,
            SettlementLongitude = p.SettlementLongitude, SettlementConfirmed = p.SettlementConfirmed,
            FullName = p.FullName, OtherName = p.OtherName, Gender = p.Gender, Generation = p.Generation,
            BirthDate = p.BirthDate, IsAlive = p.IsAlive, DeathDateSolar = p.DeathDateSolar,
            DeathDateLunarDay = p.DeathDateLunarDay, DeathDateLunarMonth = p.DeathDateLunarMonth,
            IsLeapMonth = p.IsLeapMonth, Phone = p.Phone, Address = p.Address, BurialPlace = p.BurialPlace,
            Biography = p.Biography, PrivateNotes = p.PrivateNotes, FatherId = parent?.FatherId,
            MotherId = parent?.MotherId, BirthOrder = parent?.BirthOrder, RelationType = parent?.RelationType ?? "Con ruột",
            SpouseId = marriage == null ? null : marriage.HusbandId == id ? marriage.WifeId : marriage.HusbandId,
            HasAdditionalRelations = links.Count > 1 || marriages.Count > 1
        };
    }

    public async Task<PersonSaveResult> SaveAsync(int? id, PersonEditInput input, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        var validation = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), validation, true))
            return new(null, string.Join(" ", validation.Select(x => x.ErrorMessage)));
        if (input.SettlementLatitude.HasValue != input.SettlementLongitude.HasValue)
            return new(null, "Hãy nhập đủ cặp vĩ độ và kinh độ tâm địa bàn.");
        if (input.SettlementLatitude.HasValue && (!double.IsFinite(input.SettlementLatitude.Value)
            || !double.IsFinite(input.SettlementLongitude!.Value)))
            return new(null, "Tọa độ địa bàn không hợp lệ.");
        if ((input.SettlementLatitude.HasValue || input.SettlementConfirmed)
            && (!input.SettlementLatitude.HasValue || !input.SettlementConfirmed
                || string.IsNullOrWhiteSpace(input.SettlementProvince)
                || (string.IsNullOrWhiteSpace(input.SettlementDistrict) && string.IsNullOrWhiteSpace(input.SettlementWard))))
            return new(null, "Vị trí cần tỉnh/thành, huyện hoặc xã/phường, đủ tọa độ và xác nhận tâm địa bàn của Admin.");
        if (input.BirthDate > DateTime.Today || input.DeathDateSolar > DateTime.Today)
            return new(null, "Ngày sinh / ngày mất không được ở tương lai.");
        if (input.BirthDate > input.DeathDateSolar)
            return new(null, "Ngày mất phải bằng hoặc sau ngày sinh.");
        if (input.IsAlive && (input.DeathDateSolar.HasValue || input.DeathDateLunarDay.HasValue || input.DeathDateLunarMonth.HasValue || input.IsLeapMonth || !string.IsNullOrWhiteSpace(input.BurialPlace)))
            return new(null, "Người còn sống không được có ngày mất, ngày giỗ hoặc nơi an nghỉ.");
        if (input.DeathDateLunarDay.HasValue != input.DeathDateLunarMonth.HasValue || (input.IsLeapMonth && !input.DeathDateLunarMonth.HasValue))
            return new(null, "Hãy nhập đủ ngày và tháng giỗ Âm lịch.");
        if (input.FatherId.HasValue && input.FatherId == input.MotherId)
            return new(null, "Cha và mẹ không được là cùng một người.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var p = id.HasValue ? await db.Persons.SingleOrDefaultAsync(x => x.Id == id, ct) : new Person();
        if (p == null) return new(null, NotFound: true);
        var people = await db.Persons.AsNoTracking().Select(x => new { x.Id, x.Gender }).ToDictionaryAsync(x => x.Id, ct);
        foreach (var relationId in new[] { input.FatherId, input.MotherId, input.SpouseId }.Where(x => x.HasValue))
        {
            if (relationId == id || !people.ContainsKey(relationId!.Value))
                return new(null, "Thành viên trong quan hệ không tồn tại hoặc đang được chọn là chính mình.");
        }
        if (input.FatherId.HasValue && people[input.FatherId.Value].Gender != "Nam") return new(null, "Cha phải có giới tính Nam.");
        if (input.MotherId.HasValue && people[input.MotherId.Value].Gender != "Nữ") return new(null, "Mẹ phải có giới tính Nữ.");
        if (input.SpouseId.HasValue && people[input.SpouseId.Value].Gender == input.Gender) return new(null, "Mô hình hôn nhân hiện tại yêu cầu một chồng (Nam) và một vợ (Nữ).");
        if (input.SpouseId.HasValue && (input.SpouseId == input.FatherId || input.SpouseId == input.MotherId))
            return new(null, "Vợ / chồng không được đồng thời là cha hoặc mẹ.");
        var allLinks = await db.ParentChild.ToListAsync(ct);
        if (id.HasValue)
        {
            // Iterative traversal remains finite even with pre-existing malformed/cyclic data.
            var descendants = new HashSet<int> { id.Value };
            var pending = new Queue<int>();
            pending.Enqueue(id.Value);
            var children = allLinks.SelectMany(x => new[] { (Parent: x.FatherId, x.ChildId), (Parent: x.MotherId, x.ChildId) })
                .Where(x => x.Parent.HasValue).ToLookup(x => x.Parent!.Value, x => x.ChildId);
            while (pending.TryDequeue(out var current))
                foreach (var child in children[current]) if (descendants.Add(child)) pending.Enqueue(child);
            if ((input.FatherId.HasValue && descendants.Contains(input.FatherId.Value)) || (input.MotherId.HasValue && descendants.Contains(input.MotherId.Value)))
                return new(null, "Không thể chọn con/cháu làm cha hoặc mẹ (quan hệ tạo vòng lặp).");
            if ((p.Gender != input.Gender) && (await db.Marriages.AnyAsync(x => x.HusbandId == id || x.WifeId == id, ct)
                || allLinks.Any(x => x.FatherId == id || x.MotherId == id)))
                return new(null, "Không thể đổi giới tính khi đang có quan hệ vợ/chồng hoặc con cái. Hãy xử lý các quan hệ trước.");
        }
        var marriages = id.HasValue
            ? await db.Marriages.Where(x => x.HusbandId == id || x.WifeId == id)
                .OrderBy(x => x.MarriageOrder).ThenBy(x => x.Id).ToListAsync(ct)
            : new List<Marriage>();
        if (input.SpouseId.HasValue && marriages.Skip(1).Any(x => x.HusbandId == input.SpouseId || x.WifeId == input.SpouseId))
            return new(null, "Vợ / chồng này đã có trong một hôn nhân khác của thành viên.");
        p.FullName = input.FullName.Trim(); p.OtherName = input.OtherName?.Trim(); p.Gender = input.Gender;
        p.Generation = input.Generation; p.BirthDate = input.BirthDate; p.IsAlive = input.IsAlive;
        p.DeathDateSolar = input.DeathDateSolar; p.DeathDateLunarDay = input.DeathDateLunarDay;
        p.DeathDateLunarMonth = input.DeathDateLunarMonth; p.IsLeapMonth = input.IsLeapMonth;
        p.Phone = input.Phone?.Trim(); p.Address = input.Address?.Trim(); p.BurialPlace = input.BurialPlace?.Trim();
        p.Biography = input.Biography; p.PrivateNotes = input.PrivateNotes;
        p.SettlementProvince = input.SettlementProvince?.Trim(); p.SettlementDistrict = input.SettlementDistrict?.Trim();
        p.SettlementWard = input.SettlementWard?.Trim(); p.SettlementFormerName = input.SettlementFormerName?.Trim();
        p.SettlementRegion = input.SettlementRegion; p.SettlementLatitude = input.SettlementLatitude;
        p.SettlementLongitude = input.SettlementLongitude; p.SettlementConfirmed = input.SettlementConfirmed;
        if (!id.HasValue) db.Persons.Add(p);
        await db.SaveChangesAsync(ct);
        var parentLink = allLinks.Where(x => x.ChildId == p.Id).OrderBy(x => x.Id).FirstOrDefault();
        if (input.FatherId.HasValue || input.MotherId.HasValue)
        {
            if (parentLink == null) { parentLink = new ParentChild { ChildId = p.Id }; db.ParentChild.Add(parentLink); }
            parentLink.FatherId = input.FatherId; parentLink.MotherId = input.MotherId;
            parentLink.RelationType = input.RelationType.Trim(); parentLink.BirthOrder = input.BirthOrder;
        }
        else if (parentLink != null) db.ParentChild.Remove(parentLink);
        // Edit only the first marriage, preserving every additional marriage and its metadata.
        var marriage = marriages.FirstOrDefault();
        if (input.SpouseId.HasValue)
        {
            if (marriage == null) { marriage = new Marriage(); db.Marriages.Add(marriage); }
            marriage.HusbandId = p.Gender == "Nam" ? p.Id : input.SpouseId.Value;
            marriage.WifeId = p.Gender == "Nữ" ? p.Id : input.SpouseId.Value;
        }
        else if (marriage != null) db.Marriages.Remove(marriage);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(p.Id);
    }

    public async Task<PersonSaveResult> DeleteAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var person = await db.Persons.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (person == null) return new(null, NotFound: true);
        if (await db.ParentChild.AnyAsync(x => x.FatherId == id || x.MotherId == id, ct))
            return new(null, "Không thể xóa: thành viên đang có con cái. Hãy điều chỉnh quan hệ cha mẹ của các con trước.");
        db.ParentChild.RemoveRange(await db.ParentChild.Where(x => x.ChildId == id).ToListAsync(ct));
        db.Marriages.RemoveRange(await db.Marriages.Where(x => x.HusbandId == id || x.WifeId == id).ToListAsync(ct));
        // Keep uploaded files and records; move them to the clan's shared library.
        foreach (var media in await db.MediaFiles.Where(x => x.PersonId == id).ToListAsync(ct)) media.PersonId = null;
        await db.SaveChangesAsync(ct);
        db.Persons.Remove(person);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(id);
    }
}
