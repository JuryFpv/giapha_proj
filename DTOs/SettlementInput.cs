using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.DTOs;

public class SettlementInput
{
    [StringLength(150), Display(Name = "Tỉnh / thành phố")] public string? SettlementProvince { get; set; }
    [StringLength(150), Display(Name = "Huyện / quận (nếu có)")] public string? SettlementDistrict { get; set; }
    [StringLength(150), Display(Name = "Xã / phường")] public string? SettlementWard { get; set; }
    [StringLength(300), Display(Name = "Tên địa bàn cũ / tên gọi khác")] public string? SettlementFormerName { get; set; }
    [RegularExpression("^(Bắc|Trung|Nam|Nước ngoài)$"), Display(Name = "Vùng định cư")] public string? SettlementRegion { get; set; }
    [Range(-90d, 90d), Display(Name = "Vĩ độ tâm địa bàn")] public double? SettlementLatitude { get; set; }
    [Range(-180d, 180d), Display(Name = "Kinh độ tâm địa bàn")] public double? SettlementLongitude { get; set; }
    [Display(Name = "Tôi xác nhận đây là tâm huyện / xã / phường, không phải vị trí nhà riêng")]
    public bool SettlementConfirmed { get; set; }
}
