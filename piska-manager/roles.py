import ssl, subprocess, json, os, re, sys, time, unicodedata
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.error import HTTPError, URLError

names = {
    'киберспортивный бомж':'🎮 unemployed pro', 'верховный судья':'⚖️ supreme judge',
    'кик кандидат':'🚪 pending kick', 'рация из 40 х':'🎙️ low bitrate',
    'токсичный':'☢️ toxic.exe', 'вор в законе':'🥷 godfather', 'брадок':'🤝 homie',
    'диванный эксперт':'🛋️ armchair expert', 'первоход':'🌱 newbie',
    'конченый биомусор':'💩 garbage collector', 'смотрящий за сетью':'🌐 network watcher',
    'пьяница':'🍺 drunk.exe', 'добряк':'💚 good guy'
}

def key(name):
    return ' '.join(re.findall(r'[a-zа-яё0-9]+', unicodedata.normalize('NFKC', name).lower()))

def plan(roles, channels, top):
    keys = [key(r['name']) for r in roles]
    for r, k in zip(roles, keys):
        remove = re.fullmatch(r'(?:10|[1-9]) lvl faceit', k)
        if not remove and k not in names:
            continue
        target = names.get(k)
        why = ''
        if r['managed'] or r['position'] >= top or keys.count(k) != 1:
            why = 'иерархия, интеграция или дубликат'
        elif target and key(target) in keys:
            why = 'название занято'
        elif remove and (int(r['permissions']) or any(
                p['id'] == r['id'] for c in channels for p in c.get('permission_overwrites', []))):
            why = 'есть права или настройки доступа'
        yield r, target, why

def main():
    if '--apply' in sys.argv and not sys.stdin.isatty():
        sys.exit('Для изменений нужен Терминал.')
    context = ssl.create_default_context(cafile='/etc/ssl/cert.pem')
    guild_id = '1168633708941688914'
    result = subprocess.run(['/usr/bin/security', 'find-generic-password',
                             '-a', guild_id, '-s', 'PiSka Manager Discord', '-w'],
                            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    if result.returncode:
        sys.exit('Нет доступа к записи PiSka Manager Discord. Проверь связку ключей или запусти SaveToken.command.')
    token = result.stdout.decode('utf-8', errors='replace').strip()
    if not token.isascii() or not token or any(c.isspace() for c in token):
        sys.exit('Проверь, что скопирован только токен бота.')
    def api(path, method='GET', payload=None):
        req = Request('https://discord.com/api/v10'+path,
                      data=json.dumps(payload).encode() if payload else None, method=method,
                      headers={'Authorization':'Bot '+token,'Content-Type':'application/json',
                               'User-Agent':'DiscordBot (https://discord.com, 1.0)'})
        for attempt in range(4):
            try:
                with urlopen(req, timeout=20, context=context) as res:
                    return json.loads(res.read() or 'null')
            except HTTPError as e:
                if e.code == 403 and method == 'PATCH' and '--cosmetic' in sys.argv:
                    raise PermissionError(route) from e
                if e.code != 429 or attempt == 3:
                    sys.exit(f'Discord HTTP {e.code}. Проверь доступ и повтори просмотр.')
                time.sleep(float(json.load(e)['retry_after'])+.2)
    me = api('/users/@me')
    guilds = api('/users/@me/guilds')
    matches = [g for g in guilds if g['id'] == guild_id]
    if len(matches) != 1:
        sys.exit('Ожидался один сервер PiSka SquAd. Проверь установку и название.')
    g = matches[0]
    base = '/guilds/'+g['id']
    print(me['username'], '→', g['name'], g['id'])
    def snapshot():
        return dict(roles=api(base+'/roles'), channels=api(base+'/channels'),
                    bot=api(base+'/members/'+me['id'])['roles'])
    data = snapshot()
    top = max((r['position'] for r in data['roles'] if r['id'] in data['bot']), default=0)
    path = Path(__file__).with_name(f"snapshot-{g['id']}-{time.time_ns()}.json")
    os.umask(0o077)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2))
    print('Снимок настроек:', path)
    cosmetic = '--cosmetic' in sys.argv
    if cosmetic and '--apply' in sys.argv:
        sys.exit('Выбери один режим.')
    redesign(data, top, api, base, cosmetic or '--apply' in sys.argv, cosmetic)
    if cosmetic:
        after = snapshot()
        path.with_suffix('.after.json').write_text(json.dumps(after, ensure_ascii=False, indent=2))
        spec = json.loads(Path(__file__).with_name('design.json').read_text())
        missing = []
        total = 0
        for kind in ('roles','channels'):
            actual = {x['id']:x['name'] for x in after[kind]}
            for ident, (_, target) in spec[kind].items():
                if target is not None:
                    total += 1
                    if actual.get(ident) != target:
                        missing.append(target)
        print(f'Подтверждено в Discord: {total-len(missing)} из {total}')
        if missing:
            sys.exit('Не подтверждены: '+', '.join(missing))

def redesign(data, top, api, base, apply, cosmetic=False):
    spec = json.loads(Path(__file__).with_name('design.json').read_text())
    channels = {c['id']:c for c in data['channels']}
    pending = []
    def action(label, route, method, body=None):
        print(label, flush=True)
        if apply:
            return api(route, method, body)
    for kind in ('roles','channels'):
        for item in data[kind]:
            ident = item['id']
            if ident not in spec[kind]:
                continue
            old, new = spec[kind][ident]
            if item['name'] == new:
                continue
            if item['name'] != old or (kind=='roles' and (item['managed'] or item['position']>=top)):
                print('Пропуск, изменено или недоступно:',item['name'])
                continue
            route = (base if kind=='roles' else '')+'/'+kind+'/'+ident
            if new is None:
                pending.append((item,route))
            elif any(x['name']==new for x in data[kind]):
                print('Пропуск, название занято:',new)
            else:
                try:
                    action(old+' → '+new,route,'PATCH',{'name':new})
                except PermissionError:
                    if not cosmetic:
                        raise
                    print('Пропуск, Discord 403:', old, ident, flush=True)
    if cosmetic:
        return
    for name in ['💻 developer','🎨 designer','🐧 linux user','🧠 ai enthusiast','⚙️ devops','🛠️ hardware geek']:
        if not any(key(r['name'])==key(name) for r in data['roles']):
            action('+ '+name,base+'/roles','POST',{'name':name,'permissions':'0'})
    gaming = next((c for c in channels.values() if c['type']==4 and c['name']=='~/gaming'),None)
    if not gaming:
        template = channels['1168633712888524800']
        gaming = action('+ ~/gaming',base+'/channels','POST',dict(name='~/gaming',type=4,
                        permission_overwrites=template['permission_overwrites'])) or {'id':'preview'}
    for parent, items in [(gaming['id'],['🎮・gaming','🔎・looking-for-group','🎬・clips']),
                          ('1521208615409680474',['💻・dev-chat','⚙️・hardware','🚀・projects'])]:
        for name in items:
            if not any(c['name']==name for c in channels.values()):
                action('+ '+name,base+'/channels','POST',dict(name=name,type=0,parent_id=parent))
    for role,route in pending:
        rid = role['id']
        expected = 65536 if rid=='1200464871981060187' else 0
        if int(role['permissions'])!=expected or any(p['id']==rid for c in channels.values()
                for p in c.get('permission_overwrites',[])):
            print('Пропуск, изменились права:',role['name'])
            continue
        action('Удаление '+role['name'],route,'DELETE')
    print('Запуск завершён.' if apply else 'Только просмотр.')

if __name__ == '__main__':
    try:
        main()
    except URLError as exc:
        sys.exit(f'Ошибка соединения с Discord: {type(exc.reason).__name__}')
    except TimeoutError:
        sys.exit('Discord не ответил за 20 секунд.')
