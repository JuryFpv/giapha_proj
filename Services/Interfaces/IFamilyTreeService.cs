using GiaPhaWeb.DTOs;

namespace GiaPhaWeb.Services.Interfaces;

public interface IFamilyTreeService
{
    /// <summary>
    /// Lấy toàn bộ cây phả hệ dạng cấu trúc phân cấp (chỉ gồm dữ liệu hiển thị cơ bản).
    /// </summary>
    Task<FamilyTreeDto> GetFamilyTreeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy chi tiết một thành viên. Nếu includeSensitiveInfo = false và người đó còn sống,
    /// các trường Phone, Address, BirthDate, PrivateNotes sẽ bị ẩn (null).
    /// </summary>
    Task<PersonDetailDto?> GetPersonDetailAsync(int personId, bool includeSensitiveInfo, CancellationToken cancellationToken = default);
}
