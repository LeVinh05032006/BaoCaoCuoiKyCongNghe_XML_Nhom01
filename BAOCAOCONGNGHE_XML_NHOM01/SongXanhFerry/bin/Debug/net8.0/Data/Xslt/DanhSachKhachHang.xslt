<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes"/>
  <!-- Tham số: sortBy = tên phần tử cần sắp xếp, order = ascending | descending -->
  <xsl:param name="sortBy" select="'MaKH'"/>
  <xsl:param name="order" select="'ascending'"/>
  <xsl:variable name="dtype">
    <xsl:choose>
      <xsl:when test="contains(' DiemTichLuy ', concat(' ', $sortBy, ' '))">number</xsl:when>
      <xsl:otherwise>text</xsl:otherwise>
    </xsl:choose>
  </xsl:variable>
  <xsl:template match="/">
    <html>
      <head><meta charset="utf-8"/><title>Danh sách khách hàng</title>
        <style>body{font-family:Segoe UI,Arial,sans-serif;margin:0;background:#f3f8fd;color:#12263f}
.wrap{max-width:1000px;margin:0 auto;padding:22px}
h1{margin:0 0 4px;color:#0a3d80;font-size:26px}p.sub{margin:0 0 18px;color:#5a6f88}
table{width:100%;border-collapse:collapse;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 4px 18px rgba(10,60,130,.10)}
th{background:linear-gradient(135deg,#0A5BE0,#3FB5FF);color:#fff;text-align:left;padding:11px 12px;font-size:13px;text-transform:uppercase;letter-spacing:.4px}
td{padding:10px 12px;border-top:1px solid #e6eef7;font-size:14px}tr:nth-child(even) td{background:#f7fbff}
td.n,th.n{text-align:right}.tot{margin-top:14px;font-weight:700;color:#0a3d80}
.b{display:inline-block;padding:2px 10px;border-radius:20px;font-size:12px;font-weight:700;background:#e3f1ff;color:#0a55a8}
.g{background:#ddf6ec;color:#0b7a50}.w{background:#fff1d6;color:#8a5a00}</style></head>
      <body><div class="wrap">
        <h1>Danh sách khách hàng</h1>
        <p class="sub">Dữ liệu từ KhachHang.xml. Sắp xếp theo <b><xsl:value-of select="$sortBy"/></b> (<xsl:value-of select="$order"/>).</p>
        <table>
          <tr><th>Mã KH</th><th>Họ tên</th><th>Giới tính</th><th>Ngày sinh</th><th>Điện thoại</th><th>Email</th><th class="n">Điểm</th></tr>
          <xsl:for-each select="/DanhSachKhachHang/KhachHang">
            <xsl:sort select="*[name()=$sortBy]" data-type="{$dtype}" order="{$order}"/>
            <tr>
              <td><xsl:value-of select="MaKH"/></td>
              <td><xsl:value-of select="HoTen"/></td>
              <td><xsl:value-of select="GioiTinh"/></td>
              <td><xsl:value-of select="NgaySinh"/></td>
              <td><xsl:value-of select="SoDienThoai"/></td>
              <td><xsl:value-of select="Email"/></td>
              <td class="n"><xsl:value-of select="DiemTichLuy"/></td>
            </tr>
          </xsl:for-each>
        </table>
        <div class="tot">Tổng số: <xsl:value-of select="count(/DanhSachKhachHang/KhachHang)"/> </div>
      </div></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
