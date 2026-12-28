"""Build a read-only design proof from the public local RoboLab instance."""
from pathlib import Path
from urllib.request import urlopen
import json, re

root = Path(__file__).parent
base = 'http://localhost:5191'
pages = {}
for name, path in [('Dự án','/Projects'),('Trang chủ','/'),('Chi tiết AGV','/Projects/Detail/lab-robot-agv'),('Bài viết','/Knowledge/Detail/slam-%C4%91i%E1%BB%81u-h%C6%B0%E1%BB%9Bng'),('Sản phẩm','/Projects/Completed'),
                   ('Kiến thức','/Knowledge'),('Công bố','/Research'),('Tài liệu','/Docs'),
                   ('Tạp chí','/tap-chi'),('Tra cứu','/Search?q=robot'),('Giới thiệu','/Home/About'),
                   ('Liên hệ','/Home/Contact'),('Đăng nhập','/tai-khoan/dang-nhap'),
                   ('Đăng ký','/tai-khoan/dang-ky'),('Quên mật khẩu','/tai-khoan/quen-mat-khau')]:
    try:
        with urlopen(base+path,timeout=8) as response:
            html=response.read().decode()
    except OSError as e:
        print(path,e)
        continue
    html=re.sub(r'<script\b.*?</script>|<input[^>]*__RequestVerificationToken[^>]*>|\son\w+="[^"]*"', '',html,flags=re.S|re.I)
    html=re.sub(r'(<a\b[^>]*?)href="[^"]*"',r'\1',html)
    html=html.replace('<head>',f'<head><base href="{base}/">')
    if path in ('/', '/Home/About'):
        import base64
        mask=base64.b64encode((root.parent/'wwwroot/images/robot-silhouette.svg').read_bytes()).decode()
        style=(root.parent/'wwwroot/css/home.css').read_text(encoding='utf8').replace('../images/robot-silhouette.svg','data:image/svg+xml;base64,'+mask).replace('../images/',base+'/images/')
        html=html.replace('</head>', '<style>'+style+'</style></head>')
    pages[name]=html
    print(path,len(html))

pages['Quản trị · mẫu']=pages['Đăng nhập'].split('<body')[0]+"""<body><main class="admin-main">
<header class="admin-header"><div><a>← Quản trị bài viết</a><h1>Quản lý tạp chí</h1></div>
<a class="button primary">Tạo số tạp chí</a></header>
<div style="overflow:auto"><table class="admin-table"><thead><tr><th>Tạp chí</th><th>Ngày phát hành</th><th>Biên tập</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
<tbody>"""+''.join(f'<tr><td>{title} · Số {i}</td><td>01/0{i}/2026</td><td>RoboLab</td><td>{state}</td><td><a class="button">Chỉnh sửa</a></td></tr>' for i,title,state in [(3,'Robot tự hành','Bản nháp'),(2,'Thị giác máy tính','Đã xuất bản'),(1,'Điều khiển robot','Đã xuất bản')])+'</tbody></table></div></main></body></html>'
shell=(root/'shell.html').read_text(encoding='utf8')
data=json.dumps(pages,ensure_ascii=False).replace('</','<\\/')
out=shell.replace('/*PAGES*/',data).replace('/*CSS*/',json.dumps((root/'preview.css').read_text(encoding='utf8')))
assert '__RequestVerificationToken' not in out
(root/'preview.html').write_text(out,encoding='utf8')
