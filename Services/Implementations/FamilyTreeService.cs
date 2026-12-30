using System.Data;
using Dapper;
using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Models;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Dựng cây phả hệ từ dữ liệu Persons / Marriages / ParentChild.
/// Sử dụng CTE đệ quy "WITH FamilyCTE" qua Dapper để duyệt các nhánh theo đời,
/// sau đó gắn vợ/chồng và trả về cấu trúc cây phân cấp cho Frontend.
/// </summary>
public class FamilyTreeService : IFamilyTreeService
{
    private readonly ApplicationDbContext _context;

    public FamilyTreeService(ApplicationDbContext context)
    {
        _context = context;
    }

    private sealed class FamilyCteRow
    {
        public int PersonId { get; set; }
        public int? ParentId { get; set; }
        public int Depth { get; set; }
    }

    private sealed class ParentChildRow
    {
        public int Id { get; set; }
        public int ChildId { get; set; }
        public int? FatherId { get; set; }
        public int? MotherId { get; set; }
        public string RelationType { get; set; } = string.Empty;
        public int? BirthOrder { get; set; }
    }

    /// <summary>
    /// Tạo câu SQL CTE đệ quy tương thích cả SQL Server (WITH FamilyCTE) và SQLite (WITH RECURSIVE FamilyCTE).
    /// - Anchor: các thành viên gốc (không có cha/mẹ trong ParentChild) thuộc dòng họ nội:
    ///   + Không phải là vợ (WifeId) trong bất kỳ hôn nhân nào (vợ được gắn vào thẻ chồng).
    ///   + Nếu là chồng mà người vợ lại có cha mẹ trong dữ liệu (vợ thuộc dòng họ) thì người chồng
    ///     không phải gốc, mà được gắn làm chồng trên thẻ vợ.
    /// - Recursive: đi xuống con cháu theo FatherId hoặc MotherId.
    /// </summary>
    private static string BuildCteSql(string providerName)
    {
        var isSqlServer = providerName.Contains("SqlServer", StringComparison.OrdinalIgnoreCase);
        var withClause = isSqlServer ? "WITH FamilyCTE" : "WITH RECURSIVE FamilyCTE";
        var maxRecursion = isSqlServer ? "\nOPTION (MAXRECURSION 1000)" : string.Empty;

        return $"""
            {withClause} (PersonId, ParentId, Depth) AS (
                SELECT p.Id AS PersonId, CAST(NULL AS INT) AS ParentId, 0 AS Depth
                FROM Persons p
                WHERE NOT EXISTS (
                        SELECT 1 FROM ParentChild pc WHERE pc.ChildId = p.Id
                    )
                  AND NOT EXISTS (
                        SELECT 1 FROM Marriages m WHERE m.WifeId = p.Id
                    )
                  AND NOT EXISTS (
                        SELECT 1 FROM Marriages m
                        WHERE m.HusbandId = p.Id
                          AND EXISTS (
                              SELECT 1 FROM ParentChild pc3 WHERE pc3.ChildId = m.WifeId
                          )
                    )
                UNION ALL
                SELECT pc.ChildId AS PersonId, cte.PersonId AS ParentId, cte.Depth + 1 AS Depth
                FROM FamilyCTE cte
                INNER JOIN ParentChild pc
                    ON pc.FatherId = cte.PersonId OR pc.MotherId = cte.PersonId
                WHERE pc.ChildId <> cte.PersonId
            )
            SELECT PersonId, ParentId, Depth
            FROM FamilyCTE
            ORDER BY Depth, ParentId, PersonId{maxRecursion};
            """;
    }

    public async Task<FamilyTreeDto> GetFamilyTreeAsync(CancellationToken cancellationToken = default)
    {
        var providerName = _context.Database.ProviderName ?? string.Empty;
        var cteSql = BuildCteSql(providerName);

        var multiSql = cteSql + """


            SELECT Id, FullName, OtherName, Gender, Generation, BirthDate, DeathDateSolar,
                   DeathDateLunarDay, DeathDateLunarMonth, IsLeapMonth, IsAlive, Phone, Address,
                   BurialPlace, Biography, AvatarUrl, PrivacyLevel, PrivateNotes
            FROM Persons;

            SELECT Id, HusbandId, WifeId, MarriageOrder, MarriageDate, Note
            FROM Marriages;

            SELECT Id, ChildId, FatherId, MotherId, RelationType, BirthOrder
            FROM ParentChild;
            """;

        var connection = _context.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
            await connection.OpenAsync(cancellationToken);

        List<FamilyCteRow> cteRows;
        Dictionary<int, Person> personById;
        List<Marriage> marriages;
        List<ParentChildRow> parentChildRows;

        try
        {
            using var multi = await connection.QueryMultipleAsync(
                new CommandDefinition(multiSql, cancellationToken: cancellationToken));

            cteRows = (await multi.ReadAsync<FamilyCteRow>()).ToList();
            personById = (await multi.ReadAsync<Person>()).ToDictionary(p => p.Id);
            marriages = (await multi.ReadAsync<Marriage>()).ToList();
            parentChildRows = (await multi.ReadAsync<ParentChildRow>()).ToList();
        }
        finally
        {
            if (shouldClose)
                await connection.CloseAsync();
        }

        var childIdsByParent = cteRows
            .Where(r => r.ParentId.HasValue && personById.ContainsKey(r.PersonId))
            .GroupBy(r => r.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(r => r.PersonId).Distinct().ToList());

        var rootIds = cteRows
            .Where(r => !r.ParentId.HasValue && personById.ContainsKey(r.PersonId))
            .Select(r => r.PersonId)
            .Distinct()
            .ToList();

        // Phòng trường hợp dữ liệu không có gốc (ví dụ vòng lặp cha mẹ) thì lấy thành viên đời đầu tiên làm gốc
        if (rootIds.Count == 0 && personById.Count > 0)
        {
            rootIds.Add(personById.Values
                .OrderBy(p => p.Generation)
                .ThenBy(p => p.Id)
                .First().Id);
        }

        var visitedNodes = new HashSet<int>();
        var representedIds = new HashSet<int>();
        var tree = new FamilyTreeDto();

        foreach (var rootId in rootIds
                     .OrderBy(id => personById[id].Generation)
                     .ThenBy(id => personById[id].BirthDate ?? DateTime.MaxValue)
                     .ThenBy(id => id))
        {
            var node = BuildNode(rootId, personById, childIdsByParent, marriages, parentChildRows,
                visitedNodes, representedIds);
            if (node != null)
                tree.Roots.Add(node);
        }

        tree.TotalPersons = representedIds.Count;
        tree.MaxGeneration = representedIds.Count == 0
            ? 0
            : representedIds.Where(personById.ContainsKey).Max(id => personById[id].Generation);

        return tree;
    }

    public async Task<PersonDetailDto?> GetPersonDetailAsync(
        int personId,
        bool includeSensitiveInfo,
        CancellationToken cancellationToken = default)
    {
        var person = await _context.Persons.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken);
        if (person == null)
            return null;

        var marriages = await _context.Marriages.AsNoTracking()
            .Where(m => m.HusbandId == personId || m.WifeId == personId)
            .OrderBy(m => m.MarriageOrder)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var spouseIds = marriages
            .Select(m => m.HusbandId == personId ? m.WifeId : m.HusbandId)
            .Distinct()
            .ToList();

        var spousePersons = spouseIds.Count == 0
            ? new Dictionary<int, Person>()
            : await _context.Persons.AsNoTracking()
                .Where(p => spouseIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

        var spouses = new List<SpouseDto>();
        foreach (var marriage in marriages)
        {
            var spouseId = marriage.HusbandId == personId ? marriage.WifeId : marriage.HusbandId;
            if (spousePersons.TryGetValue(spouseId, out var spouse))
                spouses.Add(MapSpouse(spouse, marriage));
        }

        var childLinks = await _context.ParentChild.AsNoTracking()
            .Where(pc => pc.FatherId == personId || pc.MotherId == personId)
            .ToListAsync(cancellationToken);

        var childIds = childLinks.Select(pc => pc.ChildId).Distinct().ToList();
        var childPersons = childIds.Count == 0
            ? new Dictionary<int, Person>()
            : await _context.Persons.AsNoTracking()
                .Where(p => childIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

        var children = childLinks
            .Where(pc => childPersons.ContainsKey(pc.ChildId))
            .OrderBy(pc => pc.BirthOrder ?? int.MaxValue)
            .ThenBy(pc => childPersons[pc.ChildId].BirthDate ?? DateTime.MaxValue)
            .ThenBy(pc => pc.ChildId)
            .Select(pc =>
            {
                var child = childPersons[pc.ChildId];
                return new ChildSummaryDto
                {
                    Id = child.Id,
                    FullName = child.FullName,
                    Gender = child.Gender,
                    IsAlive = child.IsAlive,
                    BirthYear = child.BirthDate?.Year,
                    DeathYear = child.DeathDateSolar?.Year,
                    RelationType = pc.RelationType,
                    BirthOrder = pc.BirthOrder
                };
            })
            .ToList();

        // QUY TẮC BẢO MẬT: Người chưa đăng nhập hoặc Guest không được xem
        // Phone, Address, BirthDate chi tiết, PrivateNotes của người còn sống (IsAlive = true).
        var hideSensitive = person.IsAlive && !includeSensitiveInfo;

        return new PersonDetailDto
        {
            Id = person.Id,
            FullName = person.FullName,
            OtherName = person.OtherName,
            Gender = person.Gender,
            Generation = person.Generation,
            IsAlive = person.IsAlive,
            AvatarUrl = person.AvatarUrl,
            PrivacyLevel = person.PrivacyLevel,
            BirthYear = person.BirthDate?.Year,
            DeathYear = person.DeathDateSolar?.Year,
            BirthDate = hideSensitive ? null : person.BirthDate,
            Phone = hideSensitive ? null : person.Phone,
            Address = hideSensitive ? null : person.Address,
            PrivateNotes = hideSensitive ? null : person.PrivateNotes,
            SensitiveInfoHidden = hideSensitive,
            DeathDateSolar = person.DeathDateSolar,
            DeathDateLunarDay = person.DeathDateLunarDay,
            DeathDateLunarMonth = person.DeathDateLunarMonth,
            IsLeapMonth = person.IsLeapMonth,
            BurialPlace = person.BurialPlace,
            Biography = person.Biography,
            Spouses = spouses,
            Children = children
        };
    }

    private static FamilyTreeNodeDto? BuildNode(
        int personId,
        IReadOnlyDictionary<int, Person> personById,
        IReadOnlyDictionary<int, List<int>> childIdsByParent,
        IReadOnlyList<Marriage> marriages,
        IReadOnlyList<ParentChildRow> parentChildRows,
        HashSet<int> visitedNodes,
        HashSet<int> representedIds)
    {
        if (!personById.TryGetValue(personId, out var person) || !visitedNodes.Add(personId))
            return null;

        representedIds.Add(personId);

        var spouses = GetSpouses(personId, marriages, personById);
        foreach (var spouse in spouses)
            representedIds.Add(spouse.Id);

        var node = new FamilyTreeNodeDto
        {
            Id = person.Id,
            FullName = person.FullName,
            OtherName = person.OtherName,
            Gender = person.Gender,
            Generation = person.Generation,
            BirthYear = person.BirthDate?.Year,
            DeathYear = person.DeathDateSolar?.Year,
            IsAlive = person.IsAlive,
            AvatarUrl = person.AvatarUrl,
            Spouses = spouses
        };

        if (childIdsByParent.TryGetValue(personId, out var childIds))
        {
            var orderedChildren = childIds
                .Select(childId => new
                {
                    ChildId = childId,
                    BirthOrder = parentChildRows
                        .Where(pc => pc.ChildId == childId && (pc.FatherId == personId || pc.MotherId == personId))
                        .Select(pc => pc.BirthOrder)
                        .FirstOrDefault(),
                    BirthDate = personById.TryGetValue(childId, out var child) ? child.BirthDate : null
                })
                .OrderBy(x => x.BirthOrder ?? int.MaxValue)
                .ThenBy(x => x.BirthDate ?? DateTime.MaxValue)
                .ThenBy(x => x.ChildId);

            foreach (var item in orderedChildren)
            {
                var childNode = BuildNode(item.ChildId, personById, childIdsByParent, marriages,
                    parentChildRows, visitedNodes, representedIds);
                if (childNode != null)
                    node.Children.Add(childNode);
            }
        }

        return node;
    }

    private static List<SpouseDto> GetSpouses(
        int personId,
        IReadOnlyList<Marriage> marriages,
        IReadOnlyDictionary<int, Person> personById)
    {
        var result = new List<SpouseDto>();

        foreach (var marriage in marriages
                     .Where(m => m.HusbandId == personId || m.WifeId == personId)
                     .OrderBy(m => m.MarriageOrder)
                     .ThenBy(m => m.Id))
        {
            var spouseId = marriage.HusbandId == personId ? marriage.WifeId : marriage.HusbandId;
            if (personById.TryGetValue(spouseId, out var spouse))
                result.Add(MapSpouse(spouse, marriage));
        }

        return result;
    }

    private static SpouseDto MapSpouse(Person spouse, Marriage? marriage = null) => new()
    {
        Id = spouse.Id,
        FullName = spouse.FullName,
        Gender = spouse.Gender,
        IsAlive = spouse.IsAlive,
        BirthYear = spouse.BirthDate?.Year,
        DeathYear = spouse.DeathDateSolar?.Year,
        MarriageOrder = marriage?.MarriageOrder ?? 0,
        Note = marriage?.Note
    };
}
