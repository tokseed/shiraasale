import asyncio, logging, os, subprocess, time
import discord
from inactivity import ADMIN, GUILD, Tracker, eligible

os.umask(0o077)
log = logging.getLogger('activity')
state = Tracker('activity.sqlite')
intents = discord.Intents.none()
intents.guilds = intents.members = intents.guild_messages = True
intents.guild_reactions = intents.voice_states = True
client = discord.Client(intents=intents)

def stamp(m):
    return m.joined_at.isoformat() if m.joined_at else None

def touch(m):
    if m and m.guild.id == GUILD and not m.bot and stamp(m):
        state.observe(m.id, stamp(m), time.time(), True)

@client.event
async def on_message(msg):
    if msg.guild and msg.guild.id == GUILD:
        touch(msg.guild.get_member(msg.author.id))

@client.event
async def on_raw_reaction_add(event):
    g = client.get_guild(GUILD)
    if g and event.guild_id == GUILD:
        touch(g.get_member(event.user_id))

@client.event
async def on_voice_state_update(member, before, after):
    touch(member)

@client.event
async def on_member_join(member):
    touch(member)

@client.event
async def on_raw_member_remove(event):
    if event.guild_id == GUILD:
        state.forget(event.user.id)

@client.event
async def on_disconnect():
    state.last = None

@client.event
async def on_guild_unavailable(guild):
    if guild.id == GUILD:
        state.last = None

@client.event
async def on_ready():
    log.info('Connected as %s',client.user.id)

async def check():
    g = client.get_guild(GUILD)
    if not client.is_ready() or not g or g.unavailable or not g.chunked or not g.get_role(ADMIN):
        state.last = None
        return
    now = time.time()
    state.tick(now)
    candidate = None
    for m in g.members:
        if m.bot or not stamp(m):
            continue
        if state.observe(m.id,stamp(m),now,bool(m.voice and m.voice.channel)) and eligible(g,m,g.me):
            candidate = candidate or m
    if not candidate:
        return
    # Refresh the owner, hierarchy, bot permissions and target immediately before kicking.
    fresh = await client.fetch_guild(GUILD)
    bot = await fresh.fetch_member(client.user.id)
    target = await fresh.fetch_member(candidate.id)
    current = g.get_member(candidate.id)
    if (not client.is_ready() or g.unavailable or state.last != now or not current
        or not g.chunked or not 0 <= time.time()-now < 30 or current.voice
        or not stamp(target) or stamp(target)!=stamp(current)
        or not eligible(fresh,target,bot) or not eligible(g,current,g.me)
        or not state.observe(target.id,stamp(target),time.time())):
        return
    await fresh.kick(target,reason='Six months without observed messages, reactions or voice activity')
    state.forget(target.id)
    log.info('Kicked inactive member %s',target.id)

async def watch():
    count = 0
    while True:
        try:
            await check()
            if count % 120 == 0:
                g = client.get_guild(GUILD)
                log.info('Tracking=%s kick_permission=%s',state.last is not None,
                         bool(g and g.me and g.me.guild_permissions.kick_members))
            count += 1
        except Exception:
            state.last = None
            log.exception('Activity check failed')
        await asyncio.sleep(30)

async def main():
    token = subprocess.check_output(['/usr/bin/security','find-generic-password','-a',str(GUILD),
                                     '-s','PiSka Manager Discord','-w'],text=True).strip()
    async with client:
        task = asyncio.create_task(watch())
        try:
            await client.start(token)
        finally:
            task.cancel()

logging.basicConfig(level=logging.INFO,format='%(asctime)s %(levelname)s %(message)s')
asyncio.run(main())
