using GiaPhaWeb.DTOs;

namespace GiaPhaWeb.Services.Interfaces;

/// <summary>Nghiệp vụ Phả ký &amp; Tộc ước dòng họ (bảng ClanInfo).</summary>
public interface IClanHistoryService
{
    /// <summary>Lấy nội dung Phả ký, Tộc ước, Lịch sử dòng họ (dùng giá trị mặc định nếu chưa có bản ghi).</summary>
    Task<ClanInfoDto> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Cập nhật (hoặc tạo mới) nội dung Phả ký &amp; Tộc ước; HTML được làm sạch trước khi lưu.</summary>
    Task<ClanInfoDto> UpdateAsync(ClanInfoUpdateRequest request, CancellationToken cancellationToken = default);
}
