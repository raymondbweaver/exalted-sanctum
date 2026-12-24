<Objects>
  <!--@exalt Object id="DS Brown Slimeball" type="0xb547" from="toxicSewersObjects" sha="db857206" -->
  <!--@exalt Object id="DS Yellow Slimeball" type="0xb548" from="toxicSewersObjects" sha="a99d4964" -->
  <!--@exalt Object id="DS Green Slimeball" type="0xb549" from="toxicSewersObjects" sha="d29e0c9e" -->
  <!--@exalt Object id="DS Green Magic" type="0xb54a" from="toxicSewersObjects" sha="ace657dd" -->
  <!--@exalt Object id="DS Blue Magic" type="0xb54b" from="toxicSewersObjects" sha="4f3b8ff3" -->
  <!--@exalt Object id="DS Void Slash" type="0xb54c" from="toxicSewersObjects" sha="6dc97c0b" -->
  <!--@exalt Object id="DS White Shuriken" type="0xb54d" from="toxicSewersObjects" sha="1a175e7c" -->
  <!--@exalt Object id="DS Bat" type="0x714c" from="toxicSewersObjects" sha="8f5e8bc7" -->
  <!--@exalt Object id="DS Rat" type="0x714d" from="toxicSewersObjects" sha="c962942a" -->
  <!--@exalt Object id="DS Natural Slime God" type="0x714e" from="toxicSewersObjects" sha="c9d1e0aa" -->
  <!--@exalt Object id="DS Goblin Peon" type="0x714f" from="toxicSewersObjects" sha="9c83de2c" -->
  <!--@exalt Object id="DS Goblin Warlock" type="0x7150" from="toxicSewersObjects" sha="3f0097d3" -->
  <!--@exalt Object id="DS Goblin Sorcerer" type="0x7163" from="toxicSewersObjects" sha="7acfe552" -->
  <!--@exalt Object id="DS Goblin Brute" type="0x7151" from="toxicSewersObjects" sha="8a57780f" -->
  <!--@exalt Object id="DS Goblin Knight" type="0x7152" from="toxicSewersObjects" sha="918d21f2" -->
  <!--@exalt Object id="DS Alligator" type="0x7168" from="toxicSewersObjects" sha="4cd00c6c" -->
  <!--@exalt Object id="DS Brown Slime" type="0x7153" from="toxicSewersObjects" sha="6e3c56b7" -->
  <!--@exalt Object id="DS Brown Slime Trail" type="0x7167" from="toxicSewersObjects" sha="83af7077" -->
  <!--@exalt Object id="DS Yellow Slime" type="0x7154" from="toxicSewersObjects" sha="49e2a515" -->
  <!--@exalt Object id="DS Yellow Slime Trail" type="0x7166" from="toxicSewersObjects" sha="80b4ec35" -->
  <Object type="0x7155" id="DS Gulpord the Slime God">
      <DisplayId>Gulpord the Slime God</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>toxicSewersChars16x16</File>
        <Index>1</Index>
      </AnimatedTexture>
      <HitSound>monster/slimes_hit</HitSound>
      <DeathSound>monster/slimes_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>120</Size>
      <MaxHitPoints>20000</MaxHitPoints>
      <Defense>20</Defense>
      <Quest />
      <HealthBarBoss />
      <God />
      <StasisImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <NoArticle />
      <Level>1</Level>
      <Exp>8000</Exp>
      <BXP>40000</BXP>
      <EventChestBoss />
      <TrackLoot />
      <Projectile id="0">
        <ObjectId>DS Green Slimeball</ObjectId>
        <Damage>125</Damage>
        <Speed>100</Speed>
        <LifetimeMS>1500</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Slime God Sludge</ObjectId>
        <Damage>100</Damage>
        <Speed>100</Speed>
        <LifetimeMS>4000</LifetimeMS>
        <Acceleration>-150</Acceleration>
        <AccelerationDelay>200</AccelerationDelay>
        <SpeedClamp>5</SpeedClamp>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Sharp Green Star</ObjectId>
        <Damage>0</Damage>
        <Speed>20</Speed>
        <LifetimeMS>2000</LifetimeMS>
        <ConditionEffect duration="2">Slowed</ConditionEffect>
        <Acceleration>150</Acceleration>
        <AccelerationDelay>600</AccelerationDelay>
        <SpeedClamp>120</SpeedClamp>
      </Projectile>
      <SoulboundDust prob="1" dustMin="33" dustMax="39" seasonalBonus="0.15">greenDust</SoulboundDust>
      <KillStat stat="GrotesqueKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,BOSS,BOSSFIGHT,QUEST,STASISIMMUNE,TRACKLOOT,GROTESQUE,GOD,HPSCALEONENTRY,AMULET_ADEPT</Labels>
      <SpecialSpawn category="Bis">Toxic Sewers Portal</SpecialSpawn>
      <SpecialSpawn category="Chef">Great Taco</SpecialSpawn>
      <SpecialSpawn category="PetCollector">Common Aquatic Egg</SpecialSpawn>
      <SpecialSpawn category="Generous">Quest Chest Item</SpecialSpawn>
      <SpecialSpawn category="NobleBoss">Court of Oryx Portal</SpecialSpawn>
      <SpecialSpawn category="Dimitus">Dimitus</SpecialSpawn>
      <SpecialSpawn category="Prismimic">Prismimic Summoner</SpecialSpawn>
      <SpecialSpawn category="MysteryStatPotion">Mystery Stat Pot</SpecialSpawn>
      <SpecialSpawn category="Colorful">Mystery Dye (Clothing)</SpecialSpawn>
      <SpecialSpawn category="ExaltedBanner">ExaltationBanner</SpecialSpawn>
      <SpecialSpawn category="AgentOfOryx_Armor">Agents of Oryx Shard x1</SpecialSpawn>
      <SpecialSpawn category="Souvenir_MID">Void Blade</SpecialSpawn>
      <SpecialSpawn category="Wanderer_Boss">Wander Portal Easy</SpecialSpawn>
      <SpecialSpawn category="SkinHunter" perPlayer="true">Slurp Knight Skin</SpecialSpawn>
      <SpecialSpawn category="Key_Fairy" perPlayer="true">Key Fairy Easy</SpecialSpawn>
      <SpecialSpawn category="Leprechaun_Yellow">Yellow Leprechaun</SpecialSpawn>
      <SpecialSpawn category="Easter_Loot">Loot Bunny</SpecialSpawn>
      <SpecialSpawn category="Alien_Portals">Alien Portal Randomizer</SpecialSpawn>
      <SpecialSpawn category="SHADOW_OF_THE_LEGION">NMR Portal Spawner 1</SpecialSpawn>
      <SpecialSpawn category="Mercenary_B">Mercenary B Dungeon</SpecialSpawn>
    </Object>
  <!--@exalt Object id="DS Gulpord M1" type="0x017f" from="toxicSewersObjects" sha="9cf844eb" -->
  <!--@exalt Object id="DS Gulpord M2" type="0xb550" from="toxicSewersObjects" sha="a8e86995" -->
  <!--@exalt Object id="DS Gulpord S1" type="0x7165" from="toxicSewersObjects" sha="ab339425" -->
  <!--@exalt Object id="DS Gulpord S2" type="0xb551" from="toxicSewersObjects" sha="7c89390b" -->
  <!--@exalt Object id="DS Gulpord S3" type="0xb552" from="toxicSewersObjects" sha="bc863665" -->
  <!--@exalt Object id="DS Gulpord S4" type="0xb553" from="toxicSewersObjects" sha="58da8476" -->
  <!--@exalt Object id="DS Gulpord Anchor LT" type="0xb554" from="toxicSewersObjects" sha="649e4961" -->
  <!--@exalt Object id="DS Gulpord Anchor T" type="0xb555" from="toxicSewersObjects" sha="1a0c20e5" -->
  <!--@exalt Object id="DS Gulpord Anchor RT" type="0xb556" from="toxicSewersObjects" sha="d1c8e3a5" -->
  <!--@exalt Object id="DS Gulpord Anchor R" type="0xb557" from="toxicSewersObjects" sha="1e27a1f9" -->
  <!--@exalt Object id="DS Gulpord Anchor RB" type="0xb558" from="toxicSewersObjects" sha="48494731" -->
  <!--@exalt Object id="DS Gulpord Anchor B" type="0xb559" from="toxicSewersObjects" sha="34cd58c5" -->
  <!--@exalt Object id="DS Gulpord Anchor LB" type="0xb55a" from="toxicSewersObjects" sha="1ef3cc29" -->
  <!--@exalt Object id="DS Gulpord Anchor L" type="0xb55b" from="toxicSewersObjects" sha="c8a96287" -->
  <!--@exalt Object id="DS Gulpord Anchor TL" type="0xb55c" from="toxicSewersObjects" sha="a1ee69e1" -->
  <!--@exalt Object id="DS Gulpord Anchor TR" type="0xb55d" from="toxicSewersObjects" sha="d5c49983" -->
  <!--@exalt Object id="DS Gulpord Anchor BL" type="0xb55e" from="toxicSewersObjects" sha="cd885bb2" -->
  <!--@exalt Object id="DS Gulpord Anchor BR" type="0xb55f" from="toxicSewersObjects" sha="b938f89b" -->
  <!--@exalt Object id="DS Sick" type="0x7157" from="toxicSewersObjects" sha="f70c2bd4" -->
  <!--@exalt Object id="DS Master Rat" type="0x7158" from="toxicSewersObjects" sha="4a92255f" -->
  <!--@exalt Object id="DS Master Rat Anchor" type="0xb54f" from="toxicSewersObjects" sha="07fb8daa" -->
  <!--@exalt Object id="DS Master Rat Box" type="0xb544" from="toxicSewersObjects" sha="223d734b" -->
  <!--@exalt Object id="DS Master Rat Box Correct" type="0xb54e" from="toxicSewersObjects" sha="38782af8" -->
  <!--@exalt Object id="DS Orange Turtle" type="0x7159" from="toxicSewersObjects" sha="1dcaded6" -->
  <!--@exalt Object id="DS Red Turtle" type="0x715b" from="toxicSewersObjects" sha="43c512ce" -->
  <!--@exalt Object id="DS Purple Turtle" type="0x715c" from="toxicSewersObjects" sha="06c57279" -->
  <!--@exalt Object id="DS Blue Turtle" type="0x715e" from="toxicSewersObjects" sha="8dbdc666" -->
  <!--@exalt Object id="DS Golden Rat" type="0x715f" from="toxicSewersObjects" sha="e0c8a7a9" -->
  <!--@exalt Object id="DS Golden Rat 2" type="0x3a44" from="toxicSewersObjects" sha="8f9612ba" -->
  <!--@exalt Object id="DS Gulpord Summoner" type="0x7160" from="toxicSewersObjects" sha="b32fdc9b" -->
  <!--@exalt Object id="DS Sewer Dummy" type="0x7169" from="toxicSewersObjects" sha="64358eee" -->
  <!--@exalt Object id="DS Fly" type="0x7164" from="toxicSewersObjects" sha="ed046b19" -->
  <!--@exalt Object id="DS Radioactive Fly" type="0xb53d" from="toxicSewersObjects" sha="b0d3dcfd" -->
  <!--@exalt Object id="DS Wall" type="0x0056" from="toxicSewersObjects" sha="098a9eb3" -->
  <!--@exalt Object id="DS Wall Fake" type="0xb560" from="toxicSewersObjects" sha="238c0505" -->
  <!--@exalt Object id="DS Floor Grate V" type="0x010e" from="toxicSewersObjects" sha="19d02577" -->
  <!--@exalt Object id="DS Floor Grate H" type="0x010f" from="toxicSewersObjects" sha="60d563b9" -->
  <!--@exalt Object id="DS Wall Torch" type="0x0115" from="toxicSewersObjects" sha="42836112" -->
  <!--@exalt Object id="DS Wall Lamp" type="0xb53b" from="toxicSewersObjects" sha="56ce9f3a" -->
  <!--@exalt Object id="DS Wall Pipe" type="0xb53c" from="toxicSewersObjects" sha="2d3e75de" -->
  <!--@exalt Object id="DS Wall Gate Right" type="0x0116" from="toxicSewersObjects" sha="39e91b6e" -->
  <!--@exalt Object id="DS Wall Gate Middle" type="0x0117" from="toxicSewersObjects" sha="0fc133b0" -->
  <!--@exalt Object id="DS Wall Gate Left" type="0x0118" from="toxicSewersObjects" sha="7c17de66" -->
  <!--@exalt Object id="DS Floor Grate" type="0x0119" from="toxicSewersObjects" sha="ae2de65e" -->
  <!--@exalt Object id="DS Poo" type="0x011a" from="toxicSewersObjects" sha="8a0aab63" -->
  <!--@exalt Object id="DS Bones" type="0xb53e" from="toxicSewersObjects" sha="119fd6b2" -->
  <!--@exalt Object id="DS Barrel" type="0xb53f" from="toxicSewersObjects" sha="72723557" -->
  <!--@exalt Object id="DS Barrel Sludge" type="0xb540" from="toxicSewersObjects" sha="0b1f3a37" -->
  <!--@exalt Object id="DS Barrel Lab" type="0xb541" from="toxicSewersObjects" sha="30bca979" -->
  <!--@exalt Object id="DS Lamp" type="0xb542" from="toxicSewersObjects" sha="f762e62d" -->
  <!--@exalt Object id="DS Box" type="0xb543" from="toxicSewersObjects" sha="7b605d58" -->
  <!--@exalt Object id="DS Bubble" type="0xb545" from="toxicSewersObjects" sha="e6709c75" -->
  <!--@exalt Object id="DS Filter Machine" type="0xb546" from="toxicSewersObjects" sha="6f53df1a" -->
  <!--@exalt Object id="DS Pillar" type="0x010d" from="toxicSewersObjects" sha="fa39e8a2" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
