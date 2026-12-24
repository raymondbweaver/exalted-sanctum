<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <Object type="0x5e46" id="Desire Troll">
    <Group>Candy Boss</Group>
    <Enemy />
    <BleedMax>1</BleedMax>
    <Labels>ENEMY,NATURE,GOD,QUEST,STASISIMMUNE,TRACKLOOT,BOSSFIGHT,SHORTMINIBOSS</Labels>
    <Class>Character</Class>
    <AnimatedTexture>
      <File>exaltChars16x16rEncounters</File>
      <Index>56</Index>
    </AnimatedTexture>
    <HitSound>weapon/sprite_wand</HitSound>
    <DeathSound>monster/sprites_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>140</Size>
    <ShadowSize>80</ShadowSize>
    <MaxHitPoints>10875</MaxHitPoints>
    <Defense>20</Defense>
    <Exp>5000</Exp>
    <God />
    <Quest />
    <StasisImmune />
    <Projectile id="0">
      <ObjectId>Troll Hair Whip</ObjectId>
      <Damage>120</Damage>
      <Speed>70</Speed>
      <LifetimeMS>1600</LifetimeMS>
      <Size>140</Size>
      <ConditionEffect duration="3">Hexed</ConditionEffect>
      <ConditionEffect duration="3">Stunned</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Pink Star</ObjectId>
      <Damage>90</Damage>
      <Speed>80</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <Size>80</Size>
      <ConditionEffect duration="3">Hexed</ConditionEffect>
      <ConditionEffect duration="3">Stunned</ConditionEffect>
      <MultiHit />
    </Projectile>
    <Projectile id="2">
      <ObjectId>Pink Slash</ObjectId>
      <Damage>110</Damage>
      <Speed>70</Speed>
      <LifetimeMS>1000</LifetimeMS>
      <Size>110</Size>
    </Projectile>
    <Projectile id="3">
      <ObjectId>Pink Slash</ObjectId>
      <Damage>110</Damage>
      <Speed>90</Speed>
      <LifetimeMS>600</LifetimeMS>
      <Size>110</Size>
    </Projectile>
    <HealthBarBoss radius="30" />
  </Object>
  <Object type="0x5e45" id="Swoll Fairy">
    <Group>Candy Boss</Group>
    <Enemy />
    <BleedMax>1</BleedMax>
    <Labels>ENEMY,NATURE,GOD,QUEST,STASISIMMUNE,TRACKLOOT</Labels>
    <Class>Character</Class>
    <AnimatedTexture>
      <File>exaltChars16x16rEncounters</File>
      <Index>57</Index>
    </AnimatedTexture>
    <HitSound>monster/dwarf_god_hit</HitSound>
    <DeathSound>player/paladin_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>160</Size>
    <ShadowSize>80</ShadowSize>
    <MaxHitPoints>9750</MaxHitPoints>
    <Defense>40</Defense>
    <Exp>5000</Exp>
    <God />
    <Quest />
    <StasisImmune />
    <Projectile id="0">
      <ObjectId>Magic Sparkle</ObjectId>
      <Damage>90</Damage>
      <Speed>45</Speed>
      <LifetimeMS>3400</LifetimeMS>
      <Size>120</Size>
      <Amplitude>0.4</Amplitude>
      <Frequency>0.2</Frequency>
      <MultiHit />
      <ConditionEffect duration="2">Unstable</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Magic Sparkle</ObjectId>
      <Damage>90</Damage>
      <Speed>35</Speed>
      <LifetimeMS>4400</LifetimeMS>
      <Size>150</Size>
      <Amplitude>0.4</Amplitude>
      <Frequency>0.2</Frequency>
      <MultiHit />
      <Boomerang />
      <ConditionEffect duration="2">Unstable</ConditionEffect>
    </Projectile>
    <HealthBarBoss radius="30" />
  </Object>
  <Object type="0x5e41" id="Cupcake">
    <BleedMax>1</BleedMax>
    <Labels>ENEMY,BOSS,BOSSFIGHT,CONSTRUCT,GOD,QUEST,STASISIMMUNE,TRACKLOOT,HPSCALEONENTRY,AMULET_ROOKIE</Labels>
    <Group>Candy Boss</Group>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>exaltChars16x16rEncounters</File>
      <Index>59</Index>
    </AnimatedTexture>
    <HitSound>monster/slimes_hit</HitSound>
    <DeathSound>monster/slimes_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>120</Size>
    <ShadowSize>80</ShadowSize>
    <MaxHitPoints>9750</MaxHitPoints>
    <Defense>20</Defense>
    <Exp>10000</Exp>
    <Quest />
    <God />
    <StasisImmune />
    <Projectile id="0">
      <ObjectId>happy magic</ObjectId>
      <Damage>100</Damage>
      <Speed>25</Speed>
      <LifetimeMS>10000</LifetimeMS>
      <Size>120</Size>
      <MultiHit />
      <PassesCover />
      <ArmorPiercing />
      <ConditionEffect duration="3">Hexed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>happy magic</ObjectId>
      <Damage>100</Damage>
      <Speed>30</Speed>
      <LifetimeMS>10000</LifetimeMS>
      <Size>100</Size>
      <MultiHit />
      <PassesCover />
      <ArmorPiercing />
      <ConditionEffect duration="3">Hexed</ConditionEffect>
    </Projectile>
    <HealthBarBoss radius="30" />
  </Object>
  <Object type="0x5e42" id="Gumball Machine">
    <Class>Character</Class>
    <Enemy />
    <Labels>ENEMY,MINION,TRACKLOOT</Labels>
    <OccupySquare />
    <EnemyOccupySquare />
    <NoMiniMap />
    <Static />
    <Texture>
      <File>exaltLofiObjBig</File>
      <Index>0x7c</Index>
    </Texture>
    <HitSound>monster/stone_walls_hit</HitSound>
    <DeathSound>monster/stone_walls_death</DeathSound>
    <Size>120</Size>
    <ShadowSize>0</ShadowSize>
    <MaxHitPoints>1000</MaxHitPoints>
    <Defense>10</Defense>
    <Exp>200</Exp>
    <StasisImmune />
  </Object>
  <Object type="0x5e38" id="Fairy">
    <Group>Candy Creature</Group>
    <Enemy />
    <Labels>ENEMY,MINION,NATURE,MINION_WEAK</Labels>
    <Class>Character</Class>
    <AnimatedTexture>
      <File>exaltChars8x8rEncounters</File>
      <Index>46</Index>
    </AnimatedTexture>
    <HitSound>monster/elves_hit</HitSound>
    <DeathSound>monster/dwarves_hit</DeathSound>
    <Size>120</Size>
    <ShadowSize>60</ShadowSize>
    <MaxHitPoints>1000</MaxHitPoints>
    <Defense>20</Defense>
    <Exp>150</Exp>
    <Flying />
    <Z>0.25</Z>
    <Projectile id="0">
      <ObjectId>Magic Star</ObjectId>
      <Damage>55</Damage>
      <Speed>60</Speed>
      <LifetimeMS>1000</LifetimeMS>
      <Size>80</Size>
      <MultiHit />
      <ConditionEffect duration="0.6">Unstable</ConditionEffect>
    </Projectile>
  </Object>
  <!--@exalt Object id="Magic Sparkle" type="0x2124" from="projectiles" sha="5f9be81e" -->
  <!--@exalt Object id="Magic Star" type="0x2125" from="projectiles" sha="a1da877e" -->
  <!--@exalt Object id="Troll Hair Whip" type="0x2126" from="projectiles" sha="62803c23" -->
  <!--@exalt Object id="Pink Star" type="0x2129" from="projectiles" sha="4759c4ad" -->
  <!--@exalt Object id="Pink Slash" type="0x212a" from="projectiles" sha="73eee4da" -->

  <Object type="0x23CE" id="O2 Bullet Split">
    <DisplayId>Oryx the Mad God</DisplayId>
    <Class>GameObject</Class>
    <Texture>
      <File>exaltLofiChar8x8</File>
      <Index>0xb4</Index>
    </Texture>
    <Size>0</Size>
    <Enemy />
    <Invincible />
    <Labels>ENEMY</Labels>
    <Projectile id="0">
      <ObjectId>Sun Bullet</ObjectId>
      <Damage>100</Damage>
      <Speed>65</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <Size>100</Size>
      <MultiHit />
      <ArmorPiercing />
    </Projectile>
  </Object>
  <!--@exalt Object id="Sun Bullet" type="0xab30" from="projectiles" sha="17b62f18" -->
  <!--@exalt Object id="Rototo" type="0x5e32" from="candyLand" sha="47383361" -->
  <!--@exalt Object id="Tiny Rototo" type="0x5e33" from="candyLand" sha="df0d393d" -->
  <!--@exalt Object id="Big Creampuff" type="0x5e35" from="candyLand" sha="95c0b87d" -->
  <!--@exalt Object id="Small Creampuff" type="0x5e34" from="candyLand" sha="2998f848" -->
  <!--@exalt Object id="Cream Ball" type="0x2120" from="projectiles" sha="705e1c7d" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
