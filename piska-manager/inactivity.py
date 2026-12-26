import calendar, datetime as dt, sqlite3
GUILD = 1168633708941688914
ADMIN = 1168633708941688915

def deadline(now):
    date = dt.datetime.fromtimestamp(now, dt.timezone.utc)
    year, m = divmod(date.year*12+date.month-1+6, 12)
    return date.replace(year=year, month=m+1, day=min(date.day, calendar.monthrange(year,m+1)[1])).timestamp()

def eligible(guild, member, bot):
    admin = guild.get_role(ADMIN)
    if not admin or not guild.owner_id or member.bot or member.id == guild.owner_id:
        return False
    return (not member.guild_permissions.administrator and member.top_role < admin
            and bot.guild_permissions.kick_members and member.top_role < bot.top_role)

class Tracker:
    def __init__(self, path):
        self.db = sqlite3.connect(path)
        self.db.execute('CREATE TABLE IF NOT EXISTS activity(uid INTEGER PRIMARY KEY, joined TEXT, due REAL)')
        self.db.execute('CREATE TABLE IF NOT EXISTS clock(last REAL)')
        self.last = None

    def tick(self, now):
        with self.db:
            row = self.db.execute('SELECT last FROM clock').fetchone()
            if row:
                gap = now-row[0]
                if gap < 0:
                    self.db.execute('DELETE FROM activity')
                elif self.last is None or gap > 90:
                    self.db.execute('UPDATE activity SET due=due+?', (gap,))
            self.db.execute('DELETE FROM clock')
            self.db.execute('INSERT INTO clock VALUES(?)',(now,))
        self.last = now

    def observe(self, uid, joined, now, active=False):
        with self.db:
            row = self.db.execute('SELECT joined,due FROM activity WHERE uid=?',(uid,)).fetchone()
            if not row or row[0]!=joined or active:
                self.db.execute('INSERT OR REPLACE INTO activity VALUES(?,?,?)',(uid,joined,deadline(now)))
                return False
            return now >= row[1]

    def forget(self, uid):
        with self.db:
            self.db.execute('DELETE FROM activity WHERE uid=?',(uid,))
