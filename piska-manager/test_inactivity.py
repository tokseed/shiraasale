import unittest
from types import SimpleNamespace as Obj
from inactivity import eligible, deadline, Tracker

class Rules(unittest.TestCase):
    def test_roles(self):
        guild=Obj(owner_id=1,get_role=lambda _:47)
        bot=Obj(top_role=50,guild_permissions=Obj(kick_members=True))
        m=Obj(id=2,bot=False,top_role=46,guild_permissions=Obj(administrator=False))
        self.assertTrue(eligible(guild,m,bot))
        for field,value in [('id',1),('bot',True),('top_role',47),('top_role',48),
                            ('guild_permissions',Obj(administrator=True))]:
            self.assertFalse(eligible(guild,Obj(**(vars(m)|{field:value})),bot))
        bot.guild_permissions.kick_members=False
        self.assertFalse(eligible(guild,m,bot))
        bot.guild_permissions.kick_members=True
        guild.get_role=lambda _:None
        self.assertFalse(eligible(guild,m,bot))

    def test_clock(self):
        s=Tracker(':memory:')
        s.tick(0)
        self.assertFalse(s.observe(1,'first',0))
        s.tick(600)
        self.assertFalse(s.observe(1,'first',deadline(0)))
        self.assertTrue(s.observe(1,'first',deadline(0)+600))
        self.assertFalse(s.observe(1,'first',deadline(0)+600,True))
        self.assertFalse(s.observe(1,'first',deadline(0)+601))
        self.assertFalse(s.observe(1,'rejoin',deadline(0)*3))
