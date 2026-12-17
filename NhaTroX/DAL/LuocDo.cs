namespace NhaTroX.DAL
{
    /// <summary>
    /// Lược đồ CSDL quan hệ, chuyển từ 12 lớp thực thể ở Bảng 2.18.
    /// Các bảng DangKyDichVu, ChiTietHoaDon, GiaoDichNganHang, ThongBao được thêm ở bước thiết kế
    /// để hiện thực các quan hệ nhiều-nhiều và các chức năng "gửi thông báo", "đối chiếu sao kê" trong đặc tả UC.
    /// </summary>
    internal static class LuocDo
    {
        public const string TAO_BANG = @"
CREATE TABLE IF NOT EXISTS ChuTro (
    MaChuTro     TEXT PRIMARY KEY,
    HoTen        TEXT NOT NULL,
    SDT          TEXT,
    SoTK         TEXT,
    NganHang     TEXT,
    MaBIN        TEXT,
    TenDangNhap  TEXT NOT NULL UNIQUE,
    MatKhauHash  TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS LoaiPhong (
    MaLoaiPhong  TEXT PRIMARY KEY,
    TenLoai      TEXT NOT NULL,
    DonGiaCoBan  INTEGER NOT NULL CHECK (DonGiaCoBan >= 0),
    DienTich     REAL,
    MoTa         TEXT
);

CREATE TABLE IF NOT EXISTS PhongTro (
    MaPhong        TEXT PRIMARY KEY,
    TenPhong       TEXT NOT NULL,
    Tang           INTEGER NOT NULL,
    MaLoaiPhong    TEXT NOT NULL REFERENCES LoaiPhong(MaLoaiPhong),
    GiaThueHienTai INTEGER NOT NULL CHECK (GiaThueHienTai > 0),
    TrangThai      TEXT NOT NULL,
    GhiChu         TEXT
);

CREATE TABLE IF NOT EXISTS KhachThue (
    MaKhachThue  TEXT PRIMARY KEY,
    HoTen        TEXT NOT NULL,
    CCCD         TEXT NOT NULL UNIQUE,
    NgaySinh     TEXT,
    GioiTinh     TEXT,
    SDT          TEXT NOT NULL,
    QueQuan      TEXT,
    TenDangNhap  TEXT UNIQUE,
    MatKhauHash  TEXT
);

CREATE TABLE IF NOT EXISTS PhieuDatCoc (
    MaPhieuCoc     TEXT PRIMARY KEY,
    MaPhong        TEXT NOT NULL REFERENCES PhongTro(MaPhong),
    MaKhachThue    TEXT NOT NULL REFERENCES KhachThue(MaKhachThue),
    NgayDatCoc     TEXT NOT NULL,
    SoTienCoc      INTEGER NOT NULL CHECK (SoTienCoc > 0),
    NgayNhanPhong  TEXT,
    TrangThaiCoc   TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS HopDongThue (
    MaHopDong         TEXT PRIMARY KEY,
    MaPhong           TEXT NOT NULL REFERENCES PhongTro(MaPhong),
    MaKhachThue       TEXT NOT NULL REFERENCES KhachThue(MaKhachThue),
    MaPhieuCoc        TEXT REFERENCES PhieuDatCoc(MaPhieuCoc),
    NgayLap           TEXT NOT NULL,
    NgayBatDau        TEXT NOT NULL,
    NgayKetThuc       TEXT NOT NULL,
    GiaThueThoaThuan  INTEGER NOT NULL CHECK (GiaThueThoaThuan > 0),
    TienCoc           INTEGER NOT NULL,
    DonGiaDien        INTEGER NOT NULL,
    DonGiaNuoc        INTEGER NOT NULL,
    ChiSoDienDau      INTEGER NOT NULL,
    ChiSoNuocDau      INTEGER NOT NULL,
    TrangThaiHD       TEXT NOT NULL,
    CHECK (NgayKetThuc > NgayBatDau)
);

CREATE TABLE IF NOT EXISTS DichVu (
    MaDV          TEXT PRIMARY KEY,
    TenDV         TEXT NOT NULL,
    DonViTinh     TEXT NOT NULL,
    DonGia        INTEGER NOT NULL CHECK (DonGia >= 0),
    TinhTheoChiSo INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS DangKyDichVu (
    MaHopDong  TEXT NOT NULL REFERENCES HopDongThue(MaHopDong),
    MaDV       TEXT NOT NULL REFERENCES DichVu(MaDV),
    SoLuong    INTEGER NOT NULL CHECK (SoLuong > 0),
    DonGia     INTEGER NOT NULL,
    PRIMARY KEY (MaHopDong, MaDV)
);

CREATE TABLE IF NOT EXISTS ChiSoDienNuoc (
    MaChiSo       TEXT PRIMARY KEY,
    MaPhong       TEXT NOT NULL REFERENCES PhongTro(MaPhong),
    MaHopDong     TEXT NOT NULL REFERENCES HopDongThue(MaHopDong),
    KyGhiSo       TEXT NOT NULL,
    NgayChot      TEXT NOT NULL,
    ChiSoDienCu   INTEGER NOT NULL,
    ChiSoDienMoi  INTEGER NOT NULL,
    ChiSoNuocCu   INTEGER NOT NULL,
    ChiSoNuocMoi  INTEGER NOT NULL,
    UNIQUE (MaHopDong, KyGhiSo),
    CHECK (ChiSoDienMoi >= ChiSoDienCu AND ChiSoNuocMoi >= ChiSoNuocCu)
);

CREATE TABLE IF NOT EXISTS HoaDon (
    MaHoaDon      TEXT PRIMARY KEY,
    MaHopDong     TEXT NOT NULL REFERENCES HopDongThue(MaHopDong),
    MaPhong       TEXT NOT NULL REFERENCES PhongTro(MaPhong),
    KyHoaDon      TEXT NOT NULL,
    LoaiHD        TEXT NOT NULL,
    NgayLap       TEXT NOT NULL,
    HanThanhToan  TEXT NOT NULL,
    TienPhong     INTEGER NOT NULL,
    TienDien      INTEGER NOT NULL,
    TienNuoc      INTEGER NOT NULL,
    TienDichVu    INTEGER NOT NULL,
    PhuPhi        INTEGER NOT NULL,
    TongTien      INTEGER NOT NULL,
    NoiDungCK     TEXT NOT NULL,
    MaVietQR      TEXT,
    TrangThaiTT   TEXT NOT NULL,
    KhieuNai      TEXT,
    AnhBienLai    TEXT,
    MaChiSo       TEXT REFERENCES ChiSoDienNuoc(MaChiSo)
);

CREATE TABLE IF NOT EXISTS ChiTietHoaDon (
    MaHoaDon   TEXT NOT NULL REFERENCES HoaDon(MaHoaDon) ON DELETE CASCADE,
    STT        INTEGER NOT NULL,
    MaDV       TEXT REFERENCES DichVu(MaDV),
    NoiDung    TEXT NOT NULL,
    SoLuong    REAL NOT NULL,
    DonViTinh  TEXT,
    DonGia     INTEGER NOT NULL,
    ThanhTien  INTEGER NOT NULL,
    PRIMARY KEY (MaHoaDon, STT)
);

CREATE TABLE IF NOT EXISTS PhieuThanhToan (
    MaTT          TEXT PRIMARY KEY,
    MaHoaDon      TEXT NOT NULL REFERENCES HoaDon(MaHoaDon),
    NgayTT        TEXT NOT NULL,
    SoTienThu     INTEGER NOT NULL CHECK (SoTienThu > 0),
    PhuongThuc    TEXT NOT NULL,
    MaGDNganHang  TEXT,
    GhiChu        TEXT
);

CREATE TABLE IF NOT EXISTS GiaoDichNganHang (
    MaGD          TEXT PRIMARY KEY,
    NgayGD        TEXT NOT NULL,
    SoTien        INTEGER NOT NULL,
    NoiDung       TEXT,
    MaHoaDonKhop  TEXT REFERENCES HoaDon(MaHoaDon)
);

CREATE TABLE IF NOT EXISTS PhieuYeuCauBaoTri (
    MaPhieuBT        TEXT PRIMARY KEY,
    MaPhong          TEXT NOT NULL REFERENCES PhongTro(MaPhong),
    MaKhachThue      TEXT REFERENCES KhachThue(MaKhachThue),
    NgayGui          TEXT NOT NULL,
    TieuDe           TEXT NOT NULL,
    MoTaSuCo         TEXT NOT NULL,
    MucDo            TEXT NOT NULL,
    HinhAnh          TEXT,
    LichHen          TEXT,
    NguoiSua         TEXT,
    ChiPhiSua        INTEGER NOT NULL DEFAULT 0,
    DoiTuongChiuPhi  TEXT,
    TrangThaiXL      TEXT NOT NULL,
    NgayHoanThanh    TEXT,
    MaHoaDonPhuPhi   TEXT REFERENCES HoaDon(MaHoaDon)
);

CREATE TABLE IF NOT EXISTS BienBanThanhLy (
    MaBienBan        TEXT PRIMARY KEY,
    MaHopDong        TEXT NOT NULL UNIQUE REFERENCES HopDongThue(MaHopDong),
    NgayThanhLy      TEXT NOT NULL,
    LyDo             TEXT,
    ViPhamBaoTruoc   INTEGER NOT NULL,
    ChiSoDienCuoi    INTEGER NOT NULL,
    ChiSoNuocCuoi    INTEGER NOT NULL,
    SoNgayOLe        INTEGER NOT NULL,
    ChiPhiKyCuoi     INTEGER NOT NULL,
    CongNoTonDong    INTEGER NOT NULL,
    ChiPhiKhauTru    INTEGER NOT NULL,
    TienCoc          INTEGER NOT NULL,
    SoTienHoanCoc    INTEGER NOT NULL,
    SoTienThuThem    INTEGER NOT NULL,
    HienTrangPhong   TEXT
);

CREATE TABLE IF NOT EXISTS ThongBao (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    MaKhachThue  TEXT NOT NULL REFERENCES KhachThue(MaKhachThue),
    NgayTao      TEXT NOT NULL,
    NoiDung      TEXT NOT NULL,
    DaDoc        INTEGER NOT NULL DEFAULT 0
);
";
    }
}
