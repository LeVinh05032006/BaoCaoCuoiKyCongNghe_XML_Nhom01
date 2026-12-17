<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes"/>
  <!-- Bài tập 12 - Câu 3: chuyển BaoCaoDoanhThu.xml sang HTML -->
  <xsl:template match="/BaoCaoDoanhThu">
    <html>
      <head>
        <meta charset="utf-8"/><title>Báo cáo doanh thu</title>
        <style>
          body{font-family:Segoe UI,Arial,sans-serif;margin:0;background:#f3f8fd;color:#12263f}
          .wrap{max-width:1000px;margin:0 auto;padding:22px}
          h1{margin:0;color:#0a3d80}h2{color:#0a3d80;margin:26px 0 8px;font-size:18px}
          .sum{display:flex;gap:14px;margin:16px 0}.sum div{flex:1;background:#fff;border-radius:12px;padding:14px;box-shadow:0 4px 14px rgba(10,60,130,.10)}
          .sum b{display:block;font-size:22px;color:#0A5BE0}.sum small{color:#5a6f88;text-transform:uppercase;font-size:12px}
          table{width:100%;border-collapse:collapse;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 4px 14px rgba(10,60,130,.08);font-size:14px}
          th{background:linear-gradient(135deg,#0A5BE0,#3FB5FF);color:#fff;text-align:left;padding:9px 11px;font-size:12.5px;text-transform:uppercase}
          td{padding:8px 11px;border-top:1px solid #e6eef7}.n{text-align:right}tr:nth-child(even) td{background:#f7fbff}
        </style>
      </head>
      <body><div class="wrap">
        <h1>Báo cáo doanh thu theo tuyến</h1>
        <div>Ngày lập: <xsl:value-of select="concat(substring(@ngayLap,9,2),'/',substring(@ngayLap,6,2),'/',substring(@ngayLap,1,4))"/></div>
        <div class="sum">
          <div><small>Số tuyến</small><b><xsl:value-of select="@soTuyen"/></b></div>
          <div><small>Vé đã bán</small><b><xsl:value-of select="@tongVeDaBan"/></b></div>
          <div><small>Tổng doanh thu</small><b><xsl:value-of select="format-number(@tongDoanhThu,'#,##0')"/> đ</b></div>
        </div>
        <table>
          <tr><th>Tuyến</th><th class="n">Số chuyến</th><th class="n">Vé đã bán</th><th class="n">Chưa TT</th><th class="n">Đã hủy</th><th class="n">Doanh thu</th></tr>
          <xsl:for-each select="Tuyen">
            <tr>
              <td><xsl:value-of select="TenTuyen"/></td>
              <td class="n"><xsl:value-of select="SoChuyen"/></td>
              <td class="n"><xsl:value-of select="SoVeDaBan"/></td>
              <td class="n"><xsl:value-of select="SoVeChuaThanhToan"/></td>
              <td class="n"><xsl:value-of select="SoVeDaHuy"/></td>
              <td class="n"><b><xsl:value-of select="format-number(DoanhThu,'#,##0')"/> đ</b></td>
            </tr>
          </xsl:for-each>
        </table>
        <xsl:for-each select="Tuyen[ChiTietChuyen/Chuyen]">
          <h2><xsl:value-of select="TenTuyen"/></h2>
          <table>
            <tr><th>Mã chuyến</th><th>Ngày</th><th>Giờ</th><th>Tàu</th><th class="n">Vé</th><th class="n">Doanh thu</th></tr>
            <xsl:for-each select="ChiTietChuyen/Chuyen">
              <tr>
                <td><xsl:value-of select="@ma"/></td>
                <td><xsl:value-of select="concat(substring(@ngay,9,2),'/',substring(@ngay,6,2),'/',substring(@ngay,1,4))"/></td>
                <td><xsl:value-of select="@gio"/></td>
                <td><xsl:value-of select="@tau"/></td>
                <td class="n"><xsl:value-of select="@soVe"/></td>
                <td class="n"><xsl:value-of select="format-number(@doanhThu,'#,##0')"/> đ</td>
              </tr>
            </xsl:for-each>
          </table>
        </xsl:for-each>
      </div></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
