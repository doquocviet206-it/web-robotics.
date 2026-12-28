"""Run against a published RoboLab build and a disposable local MySQL database.
Supply the publish directory and a temporary JSON file containing ConnectionStrings.MySqlDatabase
and AdminAuth.Username/Password for the test database. No email leaves the machine.
"""
import concurrent.futures
import email
import email.policy
import html
import http.cookiejar
import json
import os
import queue
import re
import secrets
import socket
import socketserver
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

PUBLIC = 'http://localhost:5321'
ADMIN = 'http://localhost:5322'
LOGIN = '/tai-khoan/dang-nhap'
REGISTER = '/tai-khoan/dang-ky'
FORGOT = '/tai-khoan/quen-mat-khau'
RESET = '/tai-khoan/dat-lai-mat-khau'
CHANGE = '/tai-khoan/doi-mat-khau'
PROFILE = '/tai-khoan/ho-so/chinh-sua'
STAFF = '/quan-tri-noi-bo/tai-khoan'
INVITE = STAFF + '/moi-nhan-su'
LOOKUP = STAFF + '/tra-cuu'
USERS = '/quan-ly-nguoi-dung'
inbox = queue.Queue()
temporary_rejections = queue.Queue()
temporary_rejections.put(True)


class Sink(socketserver.StreamRequestHandler):
    def handle(self):
        self.wfile.write(b'220 localhost test\r\n')
        while line := self.rfile.readline():
            cmd = line.split()[0].upper()
            if cmd == b'QUIT':
                self.wfile.write(b'221 Bye\r\n')
                return
            if cmd == b'RCPT' and not temporary_rejections.empty():
                temporary_rejections.get_nowait()
                self.wfile.write(b'451 Please retry\r\n')
                continue
            if cmd == b'DATA':
                self.wfile.write(b'354 Send data\r\n')
                message = bytearray()
                while (line := self.rfile.readline()) and line != b'.\r\n':
                    message.extend(line)
                inbox.put(email.message_from_bytes(bytes(message), policy=email.policy.default))
            self.wfile.write(b'250 OK\r\n')


class Client:
    def __init__(self, host=PUBLIC):
        self.host = host
        self.http = urllib.request.build_opener(urllib.request.ProxyHandler({}),
            urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))

    def page(self, path, data=None):
        body = urllib.parse.urlencode(data).encode() if data is not None else None
        with self.http.open(self.host + path, body, timeout=15) as resp:
            return html.unescape(resp.read().decode())

    def post(self, path, source=None, **data):
        form = self.page(source or path)
        data['__RequestVerificationToken'] = re.search(
            r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', form)[1]
        return self.page(path, data)

    def validate(self, code):
        return json.loads(self.post('/tai-khoan/kiem-tra-lien-ket', source=RESET, code=code))['valid']

    def reset(self, code, password):
        return self.post(RESET, code=code, newPassword=password, confirmPassword=password)


def received(address, link=True):
    message = inbox.get(timeout=10)
    assert str(message['To']) == address
    body = message.get_content()
    if not link:
        assert 'vừa được thay đổi' in body and '#code=' not in body
        return
    return re.search(re.escape(PUBLIC + RESET) + r'#code=([\w-]+)', body)[1]


def check(admin_config):
    admin = Client(ADMIN)
    admin.post(LOGIN, username=admin_config['Username'], password=admin_config['Password'])
    assert 'name="password"' not in admin.page(INVITE)
    for removed_list in (STAFF, USERS):
        try:
            admin.page(removed_list)
        except urllib.error.HTTPError as response:
            assert response.code == 404
        else:
            raise AssertionError('Legacy account list is still accessible')
    assert 'class="staff-account-row"' not in admin.page(LOOKUP)
    try:
        Client().page(RESET, {'code': 'missing-antiforgery'})
    except urllib.error.HTTPError as response:
        assert response.code == 400
    else:
        raise AssertionError('Antiforgery token was not required')
    name = 'qa_' + secrets.token_hex(6)
    address = name + '@example.test'
    original, replacement, final = (secrets.token_urlsafe(18) for _ in range(3))
    owner, guest = Client(), Client()
    owner.post(REGISTER, username=name, contact=address, password=original, confirmPassword=original)
    assert 'name="currentPassword"' in owner.page(CHANGE)
    lookup = LOOKUP + '?' + urllib.parse.urlencode({'username': name})
    rows = admin.page(lookup)
    assert rows.count('class="staff-account-row"') == 1
    uid = re.search(re.escape(name) + r'</strong>.*?/quan-ly-nguoi-dung/(\d+)/chinh-sua', rows, re.S)[1]
    edit = f'{USERS}/{uid}/chinh-sua'
    form = admin.page(edit)
    assert 'type="password"' not in form and 'PasswordHash' not in form
    admin.post(edit, username=name, role='User', newPassword=final, confirmPassword=final,
               verifiedOwner='true', ContactEmail='wrong@example.test')
    second = Client()
    second.post(LOGIN, username=name, password=original)
    assert 'name="currentPassword"' in second.page(CHANGE)
    print('PASS admin account editing cannot change passwords or redirect reset mail')

    admin.post(USERS + '/trang-thai', source=INVITE, id=uid, enabled='false')
    assert 'chưa đúng' in guest.post(LOGIN, username=name, password=original)
    guest.post(FORGOT, username=name, contact=address)
    try:
        inbox.get(timeout=2.5)
    except queue.Empty:
        pass
    else:
        raise AssertionError('Disabled account received a reset email')
    admin.post(USERS + '/trang-thai', source=INVITE, id=uid, enabled='true')
    owner.post(LOGIN, username=name, password=original)
    second.post(LOGIN, username=name, password=original)
    assert 'name="currentPassword"' in owner.page(CHANGE)
    print('PASS disabled account and reactivation')
    unknown = guest.post(FORGOT, username=name, contact='wrong@example.test')
    missing = guest.post(FORGOT, username='missing_' + name, contact=address)
    known = guest.post(FORGOT, username=name, contact=address)
    for page in [unknown, missing, known]:
        assert 'Nếu thông tin khớp' in page
    code = received(address)
    assert temporary_rejections.empty()
    print('PASS retry after SMTP 451')
    assert guest.validate(code) and guest.validate(code)
    assert not guest.validate('broken')
    assert 'khớp với ô xác nhận' in guest.post(RESET, code=code, newPassword=replacement, confirmPassword='other')
    with concurrent.futures.ThreadPoolExecutor(2) as pool:
        replies = list(pool.map(lambda _: Client().reset(code, replacement), range(2)))
    assert sum('Đã đặt lại mật khẩu' in s for s in replies) == 1
    assert not guest.validate(code)
    received(address, False)
    assert 'name="currentPassword"' not in owner.page(CHANGE)
    assert 'name="currentPassword"' not in second.page(CHANGE)
    assert 'chưa đúng' in guest.post(LOGIN, username=name, password=original)
    print('PASS matching address, malformed code, validation, concurrent redemption and session revocation')

    owner.post(LOGIN, username=name, password=replacement)
    second.post(LOGIN, username=name, password=replacement)
    guest.post(FORGOT, username=name, contact=address)
    code = received(address)
    assert 'chưa đúng' in owner.post(CHANGE, currentPassword=original, newPassword=final, confirmPassword=final)
    assert 'Đã đổi mật khẩu' in owner.post(CHANGE, currentPassword=replacement, newPassword=final, confirmPassword=final)
    received(address, False)
    assert 'name="currentPassword"' in owner.page(CHANGE)
    assert 'name="currentPassword"' not in second.page(CHANGE)
    assert not guest.validate(code)
    assert 'id="reset-password"' not in guest.reset(code, original)
    guest.post(FORGOT, username=name, contact=address)
    code = received(address)
    assert 'Đã lưu thông tin hồ sơ' in owner.post(PROFILE, ContactEmail='new'+address, currentPassword=final)
    assert not guest.validate(code)
    assert 'id="reset-password"' not in guest.reset(code, original)
    print('PASS self-service password change, other sessions, revoked links and email change')

    staff = name + '_staff'
    invite = 'staff' + address
    admin.post(STAFF + '/them', source=INVITE, username=staff, email=invite, role='Admin')
    code = received(invite)
    assert 'Đã đặt lại mật khẩu' in guest.reset(code, final)
    received(invite, False)
    invited = Client(ADMIN)
    invited.post(LOGIN, username=staff, password=final)
    assert 'name="email"' in invited.page(INVITE)
    print('PASS staff invitation, first password and sign-in')
    guest.post(FORGOT, username=name, contact='new'+address)
    code = received('new'+address)
    print('Testing server expiry with a one-minute lifetime...')
    time.sleep(62)
    assert not guest.validate(code)
    assert 'id="reset-password"' not in guest.reset(code, original)
    try:
        guest.reset(code, original)
    except urllib.error.HTTPError as rejected:
        assert rejected.code == 429
    else:
        raise AssertionError('Rate limit did not apply')
    print('PASS expired link and recovery rate limit')


def main():
    directory = Path(sys.argv[1]).resolve()
    cfg = json.loads(Path(sys.argv[2]).read_text(encoding='utf-8-sig'))
    conn = cfg['ConnectionStrings']['MySqlDatabase']
    if not re.fullmatch(r'Server=127\.0\.0\.1;Port=\d+;Database=robolab_password_test;User=\w+;Password=\w+', conn):
        raise ValueError('Use a dedicated local robolab_password_test database.')
    admin = cfg['AdminAuth']
    env = dict(os.environ, ASPNETCORE_ENVIRONMENT='Development', DOTNET_ENVIRONMENT='Development',
        ASPNETCORE_URLS=PUBLIC+';'+ADMIN, ConnectionStrings__MySqlDatabase=conn,
        AdminAuth__Username=admin['Username'], AdminAuth__Password=admin['Password'],
        AdminPortal__PublicUrl=PUBLIC, AdminPortal__Port='5322', Smtp__From='test@robolab.test',
        Smtp__Host='127.0.0.1', Smtp__Port='10289', Smtp__Username='', Smtp__Password='',
        PasswordReset__LifetimeMinutes='1', Logging__LogLevel__Default='Warning',
        Logging__LogLevel__Microsoft='Warning')
    for port in (5321, 5322):
        with socket.socket() as probe:
            probe.bind(('127.0.0.1', port))
    with socketserver.ThreadingTCPServer(('127.0.0.1', 10289), Sink) as sink:
        threading.Thread(target=sink.serve_forever, daemon=True).start()
        server = subprocess.Popen(['dotnet', 'web robotics.dll'], cwd=directory, env=env)
        try:
            for _ in range(80):
                if server.poll() is not None:
                    raise RuntimeError('Test app did not start.')
                try:
                    Client().page(LOGIN)
                    break
                except urllib.error.URLError:
                    time.sleep(.25)
            else:
                raise RuntimeError('Test app not ready.')
            check(admin)
        finally:
            server.terminate()
            server.wait(timeout=15)
            sink.shutdown()


if __name__ == '__main__':
    main()
