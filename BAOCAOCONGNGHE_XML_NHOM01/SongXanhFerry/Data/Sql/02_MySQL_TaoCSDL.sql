-- =====================================================================
-- MySQL: CSDL nguon cho Bai tap 9 va Bai tap 11 (dong bo MySQL -> XML -> SQL Server)
-- Hệ thống quản lý dịch vụ vận tải hành khách đường thủy nội địa (Sóng Xanh Ferry) - Lê Vinh - 2415053122148
-- =====================================================================
CREATE DATABASE IF NOT EXISTS vantaithuy_mysql CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE vantaithuy_mysql;
DROP TABLE IF EXISTS Ve;
DROP TABLE IF EXISTS ChuyenTau;
DROP TABLE IF EXISTS KhachHang;
DROP TABLE IF EXISTS Tuyen;
DROP TABLE IF EXISTS Tau;
DROP TABLE IF EXISTS Ben;
CREATE TABLE Ben(
    MaBen VARCHAR(10) NOT NULL PRIMARY KEY, TenBen VARCHAR(100) NOT NULL, DiaChi VARCHAR(200) NULL,
    TinhThanh VARCHAR(50) NULL, DienThoai VARCHAR(20) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Tau(
    MaTau VARCHAR(10) NOT NULL PRIMARY KEY, TenTau VARCHAR(100) NOT NULL, LoaiTau VARCHAR(30) NOT NULL,
    SoHang INT NOT NULL, SoCot INT NOT NULL, NamDong INT NOT NULL, TienNghi VARCHAR(200) NULL, TrangThai VARCHAR(20) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Tuyen(
    MaTuyen VARCHAR(10) NOT NULL PRIMARY KEY, TenTuyen VARCHAR(150) NOT NULL, MaBenDi VARCHAR(10) NOT NULL, MaBenDen VARCHAR(10) NOT NULL,
    KhoangCach INT NOT NULL, ThoiGian INT NOT NULL, MoTa VARCHAR(500) NULL,
    FOREIGN KEY (MaBenDi) REFERENCES Ben(MaBen), FOREIGN KEY (MaBenDen) REFERENCES Ben(MaBen)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE KhachHang(
    MaKH VARCHAR(10) NOT NULL PRIMARY KEY, HoTen VARCHAR(100) NOT NULL, GioiTinh VARCHAR(5) NULL, NgaySinh DATE NULL,
    SoDienThoai VARCHAR(15) NULL, Email VARCHAR(100) NULL, CCCD VARCHAR(15) NULL, DiemTichLuy INT NOT NULL DEFAULT 0
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE ChuyenTau(
    MaChuyen VARCHAR(10) NOT NULL PRIMARY KEY, MaTuyen VARCHAR(10) NOT NULL, MaTau VARCHAR(10) NOT NULL,
    NgayKhoiHanh DATE NOT NULL, GioKhoiHanh VARCHAR(5) NOT NULL, GiaVe INT NOT NULL, TrangThai VARCHAR(20) NOT NULL DEFAULT 'Mở bán',
    FOREIGN KEY (MaTuyen) REFERENCES Tuyen(MaTuyen), FOREIGN KEY (MaTau) REFERENCES Tau(MaTau)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
CREATE TABLE Ve(
    MaVe VARCHAR(10) NOT NULL PRIMARY KEY, MaChuyen VARCHAR(10) NOT NULL, MaKH VARCHAR(10) NULL, SoGhe VARCHAR(5) NOT NULL,
    LoaiKhach VARCHAR(20) NOT NULL, GiaBan INT NOT NULL, NgayDat DATE NOT NULL, TrangThai VARCHAR(20) NOT NULL,
    FOREIGN KEY (MaChuyen) REFERENCES ChuyenTau(MaChuyen), FOREIGN KEY (MaKH) REFERENCES KhachHang(MaKH)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Du lieu mau: Ben (5 dong)
INSERT INTO Ben(MaBen,TenBen,DiaChi,TinhThanh,DienThoai) VALUES
  ('BN01','Cảng Sa Kỳ','Khu cảng Sa Kỳ, Bình Sơn','Quảng Ngãi','1900 6868'),
  ('BN02','Cảng Lý Sơn','Cảng Lý Sơn, đảo Lý Sơn','Quảng Ngãi','1900 6868'),
  ('BN03','Bến Đảo Bé','Đảo Bé (An Bình), Lý Sơn','Quảng Ngãi','1900 6868'),
  ('BN04','Cảng Cửa Đại','Cảng Cửa Đại, Hội An','Đà Nẵng','1900 6868'),
  ('BN05','Bến Cù Lao Chàm','Bãi Làng, Cù Lao Chàm','Đà Nẵng','1900 6868');
-- Du lieu mau: Tau (6 dong)
INSERT INTO Tau(MaTau,TenTau,LoaiTau,SoHang,SoCot,NamDong,TienNghi,TrangThai) VALUES
  ('TA01','Sóng Xanh 01','Tàu cao tốc',14,6,2023,'Điều hòa, ghế ngả, wifi, áo phao đầy đủ','Hoạt động'),
  ('TA02','Sóng Xanh 02','Tàu cao tốc',12,6,2024,'Điều hòa, ghế ngả, wifi, áo phao đầy đủ','Hoạt động'),
  ('TA03','Hải Âu 06','Tàu cao tốc',10,6,2022,'Điều hòa, khoang hành lý lớn, áo phao đầy đủ','Hoạt động'),
  ('TA04','Tò Vò 09','Cano',4,4,2024,'Cano du lịch, ngắm cảnh trên boong, áo phao','Hoạt động'),
  ('TA05','Cù Lao Express','Tàu cao tốc',10,6,2025,'Điều hòa, ghế ngả, khoang hành lý, áo phao','Hoạt động'),
  ('TA06','Bé Xanh 02','Cano',4,4,2021,'Cano du lịch, đang bảo dưỡng định kỳ','Bảo dưỡng');
-- Du lieu mau: Tuyen (6 dong)
INSERT INTO Tuyen(MaTuyen,TenTuyen,MaBenDi,MaBenDen,KhoangCach,ThoiGian,MoTa) VALUES
  ('TU001','Sa Kỳ → Lý Sơn','BN01','BN02',28,45,'Tuyến chính đưa khách ra đảo Lý Sơn bằng tàu cao tốc, tàu chạy nhiều chuyến mỗi ngày.'),
  ('TU002','Lý Sơn → Sa Kỳ','BN02','BN01',28,45,'Chiều về từ đảo Lý Sơn vào đất liền (cảng Sa Kỳ, Quảng Ngãi).'),
  ('TU003','Lý Sơn → Đảo Bé','BN02','BN03',6,20,'Cano đưa khách tham quan Đảo Bé, nơi có bãi biển hoang sơ và làng chài nhỏ.'),
  ('TU004','Đảo Bé → Lý Sơn','BN03','BN02',6,20,'Chiều về từ Đảo Bé về cảng Lý Sơn.'),
  ('TU005','Cửa Đại → Cù Lao Chàm','BN04','BN05',18,25,'Tàu cao tốc từ cảng Cửa Đại (Hội An) ra khu dự trữ sinh quyển Cù Lao Chàm.'),
  ('TU006','Cù Lao Chàm → Cửa Đại','BN05','BN04',18,25,'Chiều về từ Cù Lao Chàm vào cảng Cửa Đại (Hội An).');
-- Du lieu mau: KhachHang (18 dong)
INSERT INTO KhachHang(MaKH,HoTen,GioiTinh,NgaySinh,SoDienThoai,Email,CCCD,DiemTichLuy) VALUES
  ('KH001','Nguyễn Văn An','Nam','1965-01-01','0912340000','an.nguyen@example.com','051200000000',0),
  ('KH002','Trần Thị Bích','Nữ','1970-08-12','0909888777','bich.tran@example.com','051200013579',260),
  ('KH003','Lê Minh Châu','Nữ','1975-03-23','0912342222','chau.le@example.com','051200027158',74),
  ('KH004','Phạm Quốc Dũng','Nam','1980-10-07','0912343333','dung.pham@example.com','051200040737',111),
  ('KH005','Huỳnh Thu Hà','Nữ','1985-05-18','0912344444','ha.huynh@example.com','051200054316',148),
  ('KH006','Võ Hoàng Long','Nam','1990-12-02','0912345555','long.vo@example.com','051200067895',185),
  ('KH007','Phan Ngọc Mai','Nữ','1995-07-13','0912346666','mai.phan@example.com','051200081474',222),
  ('KH008','Đặng Đức Phát','Nam','2000-02-24','0912347777','phat.dang@example.com','051200095053',259),
  ('KH009','Bùi Thanh Tâm','Nữ','1965-09-08','0912348888','tam.bui@example.com','051200108632',296),
  ('KH010','Đỗ Anh Tuấn','Nam','1970-04-19','0912349999','tuan.do@example.com','051200122211',333),
  ('KH011','Ngô Kim Yến','Nữ','1975-11-03','0912351110','yen.ngo@example.com','051200135790',370),
  ('KH012','Dương Gia Bảo','Nam','1980-06-14','0912352221','bao.duong@example.com','051200149369',7),
  ('KH013','Đặng Minh Khôi','Nam','1998-04-12','0905551234','khoi.dang@example.com','051200000013',0),
  ('KH014','Võ Thị Lan Anh','Nữ','2001-09-30','0906667890','lananh.vo@example.com','051200000014',0),
  ('KH201','Đinh Thị Nhung','Nữ','1995-03-09','0912000201','nhung.dinh@example.com','051401000201',10),
  ('KH202','Hồ Văn Thịnh','Nam','1987-08-21','0912000202','thinh.ho@example.com','051401000202',0),
  ('KH203','Lương Bảo Châu','Nữ','2000-12-30','0912000203','chau.luong@example.com',NULL,45),
  ('KH204','Mai Xuân Phúc','Nam','1979-05-14','0912000204','phuc.mai@example.com','051401000204',90);
-- Du lieu mau: ChuyenTau (16 dong)
INSERT INTO ChuyenTau(MaChuyen,MaTuyen,MaTau,NgayKhoiHanh,GioKhoiHanh,GiaVe,TrangThai) VALUES
  ('CT0001','TU001','TA01','2026-11-01','06:30',250000,'Mở bán'),
  ('CT0002','TU002','TA01','2026-11-01','08:30',250000,'Mở bán'),
  ('CT0003','TU001','TA01','2026-11-01','13:30',250000,'Mở bán'),
  ('CT0004','TU002','TA01','2026-11-01','15:30',250000,'Mở bán'),
  ('CT0005','TU001','TA02','2026-11-01','09:30',250000,'Mở bán'),
  ('CT0006','TU002','TA02','2026-11-01','11:30',250000,'Mở bán'),
  ('CT0007','TU001','TA03','2026-11-01','10:30',230000,'Mở bán'),
  ('CT0008','TU002','TA03','2026-11-01','14:30',230000,'Mở bán'),
  ('CT0009','TU003','TA04','2026-11-01','08:00',120000,'Mở bán'),
  ('CT0010','TU004','TA04','2026-11-01','09:00',120000,'Mở bán'),
  ('CT0011','TU003','TA04','2026-11-01','14:00',120000,'Mở bán'),
  ('CT0012','TU004','TA04','2026-11-01','15:00',120000,'Mở bán'),
  ('CT0013','TU005','TA05','2026-11-01','08:00',220000,'Mở bán'),
  ('CT0014','TU006','TA05','2026-11-01','10:00',220000,'Mở bán'),
  ('CT0015','TU005','TA05','2026-11-01','14:00',220000,'Mở bán'),
  ('CT0016','TU006','TA05','2026-11-01','16:00',220000,'Mở bán');
-- Du lieu mau: Ve (16 dong)
INSERT INTO Ve(MaVe,MaChuyen,MaKH,SoGhe,LoaiKhach,GiaBan,NgayDat,TrangThai) VALUES
  ('VE0001','CT0005','KH001','A3','Người lớn',300000,'2026-10-30','Đã thanh toán'),
  ('VE0002','CT0005','KH004','F5','Người lớn',250000,'2026-10-25','Đã thanh toán'),
  ('VE0003','CT0005','KH004','G4','Người lớn',250000,'2026-10-31','Đã hủy'),
  ('VE0004','CT0005','KH006','K3','Người lớn',250000,'2026-10-24','Đã thanh toán'),
  ('VE0005','CT0007','KH005','D4','Người cao tuổi',184000,'2026-10-28','Đã thanh toán'),
  ('VE0006','CT0007','KH001','D6','Người lớn',230000,'2026-10-26','Đã thanh toán'),
  ('VE0007','CT0007','KH006','H4','Trẻ em',115000,'2026-10-25','Đã thanh toán'),
  ('VE0008','CT0011','KH009','B2','Người lớn',120000,'2026-10-25','Đã thanh toán'),
  ('VE0009','CT0012','KH008','A2','Người lớn',120000,'2026-10-26','Đã thanh toán'),
  ('VE0010','CT0012','KH004','A3','Người lớn',120000,'2026-10-30','Đã hủy'),
  ('VE0011','CT0013','KH012','B6','Người lớn',264000,'2026-10-29','Đã thanh toán'),
  ('VE0012','CT0013','KH007','E2','Người lớn',220000,'2026-10-31','Đã thanh toán'),
  ('VE0013','CT0013','KH009','I5','Người lớn',220000,'2026-10-29','Đã thanh toán'),
  ('VE0014','CT0016','KH003','C5','Trẻ em',110000,'2026-10-29','Đã đặt'),
  ('VE0015','CT0016','KH012','G4','Trẻ em',110000,'2026-10-29','Đã đặt'),
  ('VE0016','CT0016','KH009','I2','Trẻ em',110000,'2026-10-28','Đã thanh toán');
