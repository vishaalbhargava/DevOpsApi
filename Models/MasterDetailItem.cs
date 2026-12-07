using System.ComponentModel.DataAnnotations;

namespace MasterLookup.Api.Models;

public sealed class MasterDetailItem
{
    public int Id { get; set; }
    public int MasterId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class CreateMasterDetailRequest
{
    [Range(1, int.MaxValue)]
    public int MasterId { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Value { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public int SortOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateMasterDetailRequest
{
    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Value { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public int SortOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
}

public sealed record LookupPairDto(string Key, string Value);

public sealed record LookupResponseDto(string MasterCode, string MasterName, IReadOnlyList<LookupPairDto> Items);
