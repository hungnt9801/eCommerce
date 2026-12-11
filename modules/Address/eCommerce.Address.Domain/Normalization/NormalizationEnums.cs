namespace eCommerce.Address;

/// <summary>Loại ánh xạ đơn vị cũ → mới (`ADDR-003` §5.2). Enum lưu DB chỉ **thêm ở cuối** (`D-17`).</summary>
public enum MappingKind
{
    /// <summary>Nhập nguyên đơn vị.</summary>
    Exact = 0,

    /// <summary>Chỉ một phần diện tích/dân số ⇒ **buộc** người xác nhận (BR-06).</summary>
    Partial = 1,

    /// <summary>Chỉ đổi tên.</summary>
    RenamedOnly = 2,

    /// <summary>Rút nhóm ánh xạ — **chỉ có trong file**, không lưu thành dòng (`D-106` Q18).</summary>
    Withdrawn = 3
}

/// <summary>Kết cục một dòng sổ cái chuẩn hoá. Giá trị `4` **bỏ, không tái dùng** (`D-103`).</summary>
public enum LedgerOutcome
{
    Normalized = 0,
    NeedsReview = 1,
    InvalidInput = 2,
    Unresolvable = 3
}

/// <summary>Cách ra kết quả của một dòng sổ cái. Chỉ **thêm ở cuối** (`D-17`).</summary>
public enum LedgerMethod
{
    Converted3To2 = 0,
    AlreadyTwoLevel = 1,
    ManualConfirmed = 2,
    FromCarrierData = 3,
    ManualRejected = 4,
    DeadlineExpired = 5
}

/// <summary>Lý do một ca cần người xác nhận. Chỉ **thêm ở cuối** (`D-17`, `D-97`, `D-103`).</summary>
public enum ReasonCode
{
    NoMapping = 0,
    MultipleCandidates = 1,
    PartialMapping = 2,
    NameOnlyInput = 3,
    TargetClosed = 4,

    /// <summary>**Chỉ** job soát lại ghi; đường chuẩn hoá không bao giờ trả.</summary>
    MappingSuperseded = 5
}

/// <summary>Kết cục một lô nạp ánh xạ. Chỉ **thêm ở cuối** (`D-17`).</summary>
public enum ImportOutcome
{
    Applied = 0,
    RejectedInvalidFile = 1,
    RejectedHashConflict = 2
}
